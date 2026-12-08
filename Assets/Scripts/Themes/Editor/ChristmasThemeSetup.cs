using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Game.Themes;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Theme > Christmas Setup (user, 2026-12-07: the Christmas event). Each menu fills its part of
    /// Data/Themes/Christmas Theme.asset; Theme > Christmas / Halloween does the switching. Re-runnable: a menu
    /// replaces its own rows (rows it no longer wants are put back to Halloween and dropped).
    ///
    /// 1 Snowballs: every pumpkin in the house and on the rooftop becomes a snowball. Runners (evil coal face, hats
    /// kept), faced pumpkins (tutorial start, nesting, Pumpkin_00, bug pumpkin, whack machine heads), plain ones (the
    /// Pumpkin Man's balls, candy basket, secret giant, the opening's pumpkins), the fat and rolling ones, the whack
    /// mob's head, and their broken pieces (snow chunks with the old pieces' names, places and colliders). The house's
    /// pumpkin props too: the pumpkin rooms' pumpkins (balls and little snowmen), the candle bowl, the radios (a snowman
    /// head under the horn), the candy bag (a Santa sack), the bosses' crown (a Santa hat) and pumpkin butt (a snow
    /// shell). The pumpkin boss becomes a snowman on its own bones (BuildBossMesh: every move plays as it is; snow-coloured
    /// cracks); the rooftop's giant keeps its skeleton under a snow head (BuildGiantMesh). The 3 gates with the
    /// PlayGround around them, and the tree pumpkins (pine cones: 2 Pine Tree) keep theirs. The
    /// models come from Exports/Xmas/tools/xmas_models.py (Blender); each Christmas mesh has the name of the Halloween
    /// mesh it stands in for.
    ///
    /// 2 Pine Tree: the rooftop's Pumpkin_Tree becomes a snowy pine with lights and baubles on the old tree's bones
    /// (BuildPineMesh), its pumpkin slots on the pine's branch tips; the throwable and growing pumpkins become pine cones.
    /// The green stone pumpkin in its crown is a snowball (1 Snowballs) and bursts into snow chunks.
    ///
    /// 3 Snow Bugs: the spiders', cockroaches' and bees' pumpkin materials wear Christmas copies of their colour
    /// textures (Exports/Xmas/tools/snow_bugs.py): snow-white shells with twig legs (the bee: candy-cane stripes),
    /// holly-green shells for the small, fat and boss bugs, ice-blue ghosts. Same UVs, glow and normal maps.
    ///
    /// 4 Prints: the furniture atlas's Halloween prints get a Christmas copy of the atlas (Bedroom_Set_1_Mat_Xmas): the
    /// 3 paintings (a snowball hit by a slipper, a club, a hammer), the round rug, the bedding, the pillow, 3 book covers
    /// and the sleeping pumpkin's hat. Only the parts that show a print wear it (PrintParts); everything else that
    /// borrows colours from the atlas keeps the Halloween one.
    ///
    /// 5 Rooms: the kit rooms' wallpapers (the bedroom's deep red with a gold damask, the living room's green and red
    /// stripes; drips, moss and dirt gone) and the rooftop (snow on the stones and the pit, a snowed-over lid whose
    /// carved pumpkin is a snowball with red eyes, frosted walls with rime) wear Christmas copies of their textures
    /// (Exports/Xmas/tools/xmas_rooms.py), swapped on the materials (RoomTextures); the lid's purple ring light turns
    /// frost blue like the pit's glow (RoomColours). The bedroom base's bunting flags go red, white and green.
    ///
    /// 6 Snow and Sky: the night sky gets moonlit snow clouds and the tree drops snowflake crystals instead of maple
    /// leaves (Exports/Xmas/tools/xmas_sky.py, SkyTextures); the sky's red glow on the south horizon turns frost blue
    /// (SkyColours). The falling snow round the player has no rows: on
    /// Christmas, Game.Themes.ThemeSnowfall makes Resources/Themes/Xmas_Snowfall when the game starts.
    ///
    /// 7 Decor: strings of lights along the tops of the kit rooms' walls, wreaths, garlands and stockings on them, a
    /// candy cane on each corner block of the rooftop and a little tree with gifts in its north arm (Themes/Christmas/
    /// Decor prefabs, placed in the kit and rooftop prefabs, off on Halloween; the rows switch them on).
    /// </summary>
    public static class ChristmasThemeSetup
    {
        private const string Tag = "[Christmas Setup]";
        private const string MenuRoot = "Tools/429 Game/Theme/Christmas Setup/";
        public const string Folder = "Assets/Themes/Christmas";
        public const string ModelsFolder = Folder + "/Models";
        public const string MaterialsFolder = Folder + "/Materials";
        public const string TexturesFolder = Folder + "/Textures";
        public const string PaletteMatPath = MaterialsFolder + "/Xmas_Palette_Mat.mat";
        public const string PalettePng = TexturesFolder + "/Xmas_Palette.png";
        public const string PaletteEmissionPng = TexturesFolder + "/Xmas_Palette_Emission.png";
        public const string AtlasMatPath = "Assets/Materials/Bedroom_Set_1_Mat.mat";
        private const string GameScene = "Assets/Scenes/2 Game Scene.unity";
        private const string MobModel = "Assets/Models/Enemies/Pumpkin_Mob.fbx";
        private const string MobSnowPath = ModelsFolder + "/Pumpkin_Mob_Snow.asset";
        private const string BossModel = "Assets/Models/Enemies/Pumpkin_Boss_Z.fbx";
        private const string BossMeshName = "pumpkin_boss";
        private const string BossPartsFbx = "Snowman_Boss_Parts.fbx";
        private const string BossSnowPath = ModelsFolder + "/Snowman_Boss_Z.asset";
        private const string BossCracksMat = "Assets/Materials/Boss/Boss_Butt_Cracks.mat";
        private const string GiantModel = "Assets/Models/Enemies/Pumpkin_Boss.fbx";
        private const string GiantMeshName = "Pumpkin_Boss";
        private const string GiantSnowPath = ModelsFolder + "/Pumpkin_Giant_Snow.asset";
        private const string SnowballNote = "Snowballs";

        // Halloween models whose meshes become snowballs: each mesh's stand-in has the same name in the Christmas file.
        private static readonly Dictionary<string, string> Twins = new()
        {
            { "Assets/Models/Bedroom_Stuffs/pumpkin_evil.fbx", "Snowball_Evil.fbx" },
            { "Assets/Models/Bedroom_Stuffs/pumpkin_0.fbx", "Snowball_Face.fbx" },
            { "Assets/Models/Bedroom_Stuffs/pumpkin_1.fbx", "Snowball_Plain.fbx" },
            { "Assets/Models/Bedroom_Stuffs/pumpkin_fat.fbx", "Snowball_Fat.fbx" },
            { "Assets/Models/Bedroom_Stuffs/pumpkin_bowling_enemy.fbx", "Snowball_Bowling.fbx" },
            { "Assets/Models/Bedroom_Stuffs/Furniture_Drops/pumpkin_evil_0_drop.fbx", "Snow_Chunks_Evil.fbx" },
            { "Assets/Models/Bedroom_Stuffs/Furniture_Drops/pumpkin_0_drop.fbx", "Snow_Chunks_Face.fbx" },
            { "Assets/Models/Bedroom_Stuffs/Furniture_Drops/pumpkin_2_Drop.fbx", "Snow_Chunks_Plain.fbx" },  // the plain pumpkins' pieces (pine cones too)
            // The house's pumpkin props.
            { "Assets/Models/Bedroom_Stuffs/pumpkin_Z.fbx", "Snowball_Z.fbx" },                       // pumpkin rooms: balls + little snowmen
            { "Assets/Models/Bedroom_Stuffs/pumpkin_2.fbx", "Snow_Candle_Bowl.fbx" },                 // Pumpkin_Candle's bowl
            { "Assets/Models/Bedroom_Stuffs/pumpkin_4.fbx", "Snow_Butt.fbx" },                        // the bee/spider bosses' butt
            { "Assets/Models/Bedroom_Stuffs/pumpkin_crown.fbx", "Santa_Hat.fbx" },                    // the bosses' crown
            { "Assets/Models/Bedroom_Stuffs/pumpkin_bag.fbx", "Santa_Sack.fbx" },                     // candy bag
            { "Assets/Models/Bedroom_Stuffs/pumpkin_music_player.fbx", "Snow_Music_Player.fbx" },     // radios
            { "Assets/Models/Bedroom_Stuffs/Furniture_Drops/pumpkin_bag_drop.fbx", "Santa_Sack_Chunks.fbx" },
            { "Assets/Models/Bedroom_Stuffs/Furniture_Drops/pumpkin_music_player_drop.fbx", "Snow_Music_Player_Chunks.fbx" },
            // The pine's crown lump (Pumpkin_Tree's green stone pumpkin) and its pieces (the rooftop's old stone gate
            // pumpkins, switched off, break into the same pieces).
            { "Assets/Models/Bedroom_Stuffs/Stone_Pumpkin.fbx", "Snow_Boulder.fbx" },
            { "Assets/Models/Bedroom_Stuffs/Furniture_Drops/Stone_Pumpkin_Drop.fbx", "Snow_Boulder_Chunks.fbx" },
        };

        // Halloween models painted with their own textures (stone), not the atlas: their snow stand-ins wear the palette
        // in every slot.
        private static readonly HashSet<string> PaletteAlways = new() { "Stone_Pumpkin.fbx", "Stone_Pumpkin_Drop.fbx" };

        // Prefabs that keep their pumpkins: the 3 gates and the PlayGround around them (user: they stay Halloween) and
        // the tree pumpkins (pine cones).
        private static readonly string[] Keep = { "/Gates/", "PlayGround", "Play_Ground", "Ball_Valley", "BallValley", "Junkyard", "/Pumpkin_On_Tree.prefab" };

        [MenuItem(MenuRoot + "1 Snowballs", false, 40)]
        private static void SnowballsMenu() => Snowballs(false);

        // ---------------------------------------------------------------- 1 snowballs

        /// <summary>Adds the snowball rows (DryRun: only reports what it would do). Returns the report.</summary>
        public static string Snowballs(bool dryRun)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            // It reads the Halloween pumpkins: on Christmas the prefabs already wear the snowballs (and every row would
            // look unwanted).
            if (ThemeMenu.Current != ThemeState.Halloween) return Log("switch to Halloween first (Theme > Halloween).");
            var report = new StringBuilder($"{Tag} 1 Snowballs{(dryRun ? " (dry run)" : "")}:\n");
            Material palette = null;
            Mesh mobSnow = null, bossSnow = null, giantSnow = null;
            if (!dryRun)
            {
                PrepareImports(report);
                palette = PaletteMaterial();
                mobSnow = BuildMobMesh(report);
                bossSnow = BuildBossMesh(report);
                giantSnow = BuildGiantMesh(report);
            }
            else
            {
                palette = AssetDatabase.LoadAssetAtPath<Material>(PaletteMatPath);
                mobSnow = AssetDatabase.LoadAssetAtPath<Mesh>(MobSnowPath);
                bossSnow = AssetDatabase.LoadAssetAtPath<Mesh>(BossSnowPath);
                giantSnow = AssetDatabase.LoadAssetAtPath<Mesh>(GiantSnowPath);
            }
            var atlas = AssetDatabase.LoadAssetAtPath<Material>(AtlasMatPath);
            var atlasTex = atlas != null ? atlas.GetTexture("_BaseMap") : null;

            var twins = TwinMeshes(report);
            var mobMesh = AssetDatabase.LoadAllAssetsAtPath(MobModel).OfType<Mesh>().FirstOrDefault(m => m.name == "Pumpkin_Mob");
            if (mobMesh != null) twins[mobMesh] = mobSnow; // may be null in a first dry run
            // The pumpkin boss becomes the snowman (same bones and moves); its crack overlay stays on its last slot.
            var bossMesh = AssetDatabase.LoadAllAssetsAtPath(BossModel).OfType<Mesh>().FirstOrDefault(m => m.name == BossMeshName);
            if (bossMesh != null) twins[bossMesh] = bossSnow;
            // The rooftop's giant: the same skeleton with a snow head (the palette on its atlas slot; the barrel stays).
            var giantMesh = AssetDatabase.LoadAllAssetsAtPath(GiantModel).OfType<Mesh>().FirstOrDefault(m => m.name == GiantMeshName);
            if (giantMesh != null) twins[giantMesh] = giantSnow;

            var plans = new List<(string prefab, List<ThemeSwap> specs)>();
            var inherited = new List<(string prefab, string part, string from)>();
            var kept = new List<string>();
            var otherMats = new Dictionary<Material, List<string>>();
            var scanned = new HashSet<string>();
            int renderers = 0;
            var used = UsedPrefabs();

            // A copy of the atlas material that lives in a model, or that other parts wear too (e.g. the candy bag's
            // Bedroom_Furniture_Set1 from The_Droplet.fbx, also on the gate's bags): the snowball's slot gets the
            // palette material instead, and the material itself is never changed.
            var sharedAtlas = new Dictionary<Material, bool>();
            var slotSwapped = new Dictionary<Material, int>();
            bool SharedAtlasCopy(Material m)
            {
                if (!sharedAtlas.TryGetValue(m, out bool yes))
                {
                    bool painted = atlasTex != null && m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") == atlasTex;
                    bool ownFile = AssetDatabase.GetAssetPath(m).EndsWith(".mat", StringComparison.OrdinalIgnoreCase);
                    sharedAtlas[m] = yes = painted && (!ownFile || CountOtherUsers(m, used, twins) > 0);
                }
                return yes;
            }
            foreach (var path in used)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (asset == null || !asset.GetComponentsInChildren<Renderer>(true).Any(r => MeshOf(r, out _) is Mesh m && twins.ContainsKey(m))) continue;
                if (Keep.Any(k => path.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0)) { kept.Add(path); continue; }
                scanned.Add(path);
                var specs = new List<ThemeSwap>();
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                    {
                        var mesh = MeshOf(r, out var meshComp);
                        if (mesh == null || !twins.TryGetValue(mesh, out var twin)) continue;
                        renderers++;
                        string part = ThemeMenu.PathOf(r.transform, root.transform);
                        if (ThemeMenu.FindPart(root.transform, part) != r.transform)
                        {
                            report.AppendLine($"  can't name {path} {part}: skipped");
                            continue;
                        }
                        bool skinned = meshComp is SkinnedMeshRenderer;
                        string note = SnowballNote + ": " + mesh.name;
                        if (AuthoredHere(meshComp, "m_Mesh", out string from))
                            specs.Add(Spec(part, skinned ? "SkinnedMeshRenderer" : "MeshFilter", "m_Mesh", ThemeValueKind.Object, twin, 0f, note));
                        else inherited.Add((path, part, from));

                        // Broken pieces: their box colliders were fitted to the pumpkin pieces; refit them to the snow
                        // chunks (same padding) so a chunk rests on the floor instead of floating or sinking.
                        if (twin != null && AssetDatabase.GetAssetPath(mesh).Contains("/Furniture_Drops/") && r.TryGetComponent(out BoxCollider box))
                        {
                            Bounds hb = mesh.bounds, xb = twin.bounds;
                            var c = xb.center + (box.center - hb.center);
                            var s = Vector3.Max(xb.size + (box.size - hb.size), Vector3.one * 0.01f);
                            for (int a = 0; a < 3; a++)
                            {
                                string ax = "xyz"[a].ToString();
                                if (Mathf.Abs(c[a] - box.center[a]) > 1e-4f && AuthoredHere(box, "m_Center." + ax, out _))
                                    specs.Add(Spec(part, "BoxCollider", "m_Center." + ax, ThemeValueKind.Float, null, c[a], note));
                                if (Mathf.Abs(s[a] - box.size[a]) > 1e-4f && AuthoredHere(box, "m_Size." + ax, out _))
                                    specs.Add(Spec(part, "BoxCollider", "m_Size." + ax, ThemeValueKind.Float, null, s[a], note));
                            }
                        }

                        var mats = r.sharedMaterials;
                        if (mesh == mobMesh)
                        {
                            // The mob keeps its skeleton on slot 0 (the atlas); the snow head is the merged mesh's
                            // second part and wears the palette in a second slot.
                            if (AuthoredHere(r, "m_Materials.Array.size", out _))
                            {
                                specs.Add(Spec(part, "Renderer", "m_Materials.Array.size", ThemeValueKind.Float, null, 2f, note));
                                specs.Add(Spec(part, "Renderer", "m_Materials.Array.data[1]", ThemeValueKind.Object, palette, 0f, note));
                            }
                            continue;
                        }
                        bool always = PaletteAlways.Contains(Path.GetFileName(AssetDatabase.GetAssetPath(mesh)));
                        for (int i = 0; i < mats.Length; i++)
                        {
                            if (mats[i] == null) continue;
                            if (!always && mats[i] != atlas)
                            {
                                if (SharedAtlasCopy(mats[i]))
                                    slotSwapped[mats[i]] = slotSwapped.TryGetValue(mats[i], out int c) ? c + 1 : 1;
                                else
                                {
                                    if (!otherMats.TryGetValue(mats[i], out var list)) otherMats[mats[i]] = list = new List<string>();
                                    list.Add(path + " " + part);
                                    continue;
                                }
                            }
                            string prop = $"m_Materials.Array.data[{i}]";
                            if (AuthoredHere(r, prop, out _))
                                specs.Add(Spec(part, "Renderer", prop, ThemeValueKind.Object, palette, 0f, note));
                        }
                    }
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
                if (specs.Count > 0) plans.Add((path, specs));
            }

            // Values that come from a prefab this menu doesn't change stay pumpkins: say so.
            foreach (var (prefab, part, from) in inherited)
                if (!scanned.Contains(from) && from.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
                    report.AppendLine($"  stays a pumpkin: {prefab} {part} (its mesh comes from {from}, not changed)");

            // Materials other than the atlas on swapped parts: an atlas-painted one (whack rainbow/clock) gets the palette
            // in its texture slots if only snowballs wear it; a plain-colour one (gold) needs nothing.
            var matRows = new List<(Material mat, string prop)>();
            foreach (var kv in otherMats)
            {
                var m = kv.Key;
                bool atlasPainted = m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") == atlasTex && atlasTex != null;
                if (!atlasPainted) { report.AppendLine($"  {m.name} (plain colour) kept on {kv.Value.Count} snowballs"); continue; }
                int others = CountOtherUsers(m, used, twins);
                if (others > 0)
                {
                    report.AppendLine($"  {m.name}: atlas-painted but {others} other parts wear it too: left alone (check it)");
                    continue;
                }
                matRows.Add((m, "_BaseMap"));
                if (m.HasProperty("_EmissionMap") && m.GetTexture("_EmissionMap") == atlasTex) matRows.Add((m, "_EmissionMap"));
                report.AppendLine($"  {m.name}: palette in its texture slots ({kv.Value.Count} snowballs)");
            }
            foreach (var kv in slotSwapped)
                report.AppendLine($"  {kv.Key.name} ({AssetDatabase.GetAssetPath(kv.Key)}): other parts wear it too, so {kv.Value} snowball slots get the palette material");
            // The snowman boss's cracks: snow colours on the crack overlay.
            var cracks = bossSnow != null ? AssetDatabase.LoadAssetAtPath<Material>(BossCracksMat) : null;
            var crackRows = cracks != null ? SnowCracks.Where(c => cracks.HasProperty(c.prop)).ToList() : new List<(string prop, Color color)>();
            if (crackRows.Count > 0) report.AppendLine($"  {cracks.name}: snow colours ({crackRows.Count} colours)");

            int rows = plans.Sum(p => p.specs.Count) + matRows.Count + crackRows.Count;
            report.AppendLine($"  {renderers} pumpkin parts in {scanned.Count} prefabs -> {rows} rows in {plans.Count} prefabs " +
                              $"({inherited.Count} parts follow another prefab or model already counted).");
            foreach (var p in plans)
                report.AppendLine($"    {p.prefab}: {p.specs.Count}");
            if (kept.Count > 0) report.AppendLine("  kept pumpkins (gates, tree): " + string.Join(", ", kept.Select(Path.GetFileNameWithoutExtension)));

            if (!dryRun)
            {
                var pack = ThemeMenu.Pack(ThemeState.Christmas);
                // Drop this menu's old rows that aren't wanted any more.
                var want = new HashSet<string>(plans.SelectMany(p => p.specs.Select(s => Key(AssetDatabase.LoadAssetAtPath<GameObject>(p.prefab), s.path, s.component, s.property))));
                foreach (var (m, prop) in matRows)
                {
                    want.Add(Key(m, "", "", prop));
                    if (prop == "_BaseMap") want.Add(Key(m, "", "", "_MainTex"));
                }
                foreach (var (prop, _) in crackRows) want.Add(Key(cracks, "", "", prop));
                var old = pack.swaps.Where(r => r.note != null && r.note.StartsWith(SnowballNote) && !want.Contains(Key(r.asset, r.path, r.component, r.property))).ToList();
                if (old.Count > 0) report.AppendLine($"  {ThemeMenu.RemoveRows(pack, old)} old rows dropped.");
                try
                {
                    for (int i = 0; i < plans.Count; i++)
                    {
                        EditorUtility.DisplayProgressBar("Christmas Setup", "Snowballs: " + plans[i].prefab, (float)i / plans.Count);
                        ThemeMenu.SetRows(pack, plans[i].prefab, plans[i].specs);
                    }
                    var paletteTex = AssetDatabase.LoadAssetAtPath<Texture2D>(PalettePng);
                    foreach (var (m, prop) in matRows)
                        ThemeMenu.SetTexture(pack, m, prop, paletteTex, SnowballNote + ": " + m.name);
                    foreach (var (prop, color) in crackRows)
                        ThemeMenu.SetOnAsset(pack, cracks, prop, ThemeValueKind.Color, null, color, 0f, SnowballNote + ": boss cracks in snow");
                }
                finally { EditorUtility.ClearProgressBar(); }
                EditorUtility.SetDirty(pack);
                AssetDatabase.SaveAssets();
                report.AppendLine($"  The Christmas pack has {pack.swaps.Count} rows now. Theme > Christmas puts them on.");
            }
            Debug.Log(report.ToString());
            return report.ToString();
        }

        private static ThemeSwap Spec(string part, string component, string property, ThemeValueKind kind, Object obj, float number, string note) =>
            new() { path = part, component = component, property = property, kind = kind, themeObject = obj, themeFloat = number, note = note };

        private static string Key(Object asset, string path, string component, string property) =>
            (asset != null ? asset.GetInstanceID().ToString() : "null") + "|" + path + "|" + component + "|" + property;

        private static Mesh MeshOf(Renderer r, out Component meshComponent)
        {
            meshComponent = null;
            if (r is SkinnedMeshRenderer s) { meshComponent = s; return s.sharedMesh; }
            if (r is MeshRenderer && r.TryGetComponent(out MeshFilter f)) { meshComponent = f; return f.sharedMesh; }
            return null;
        }

        /// <summary>
        /// True when a prefab sets the value itself: its own object, an override, or a value that comes straight from a
        /// model (the first prefab over a model is where a swap goes). A value inherited from another prefab is that
        /// prefab's row (From names it).
        /// </summary>
        private static bool AuthoredHere(Object component, string property, out string from)
        {
            from = "";
            var p = new SerializedObject(component).FindProperty(property);
            if (p == null) return false;
            if (!PrefabUtility.IsPartOfPrefabInstance(component) || p.prefabOverride) return true;
            var src = PrefabUtility.GetCorrespondingObjectFromSource(component);
            from = src != null ? AssetDatabase.GetAssetPath(src) : "";
            return !from.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Prefabs the game uses: 2 Game Scene and everything in Resources, with all they pull in.</summary>
        public static List<string> UsedPrefabs()
        {
            var roots = new List<string> { GameScene };
            roots.AddRange(AssetDatabase.FindAssets("", new[] { "Assets/Resources" }).Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => !AssetDatabase.IsValidFolder(p)));
            return AssetDatabase.GetDependencies(roots.ToArray(), true)
                .Where(p => p.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase)).OrderBy(p => p).ToList();
        }

        private static Dictionary<Mesh, Mesh> TwinMeshes(StringBuilder report)
        {
            var map = new Dictionary<Mesh, Mesh>();
            foreach (var kv in Twins)
            {
                var xmas = new Dictionary<string, Mesh>();
                foreach (var m in AssetDatabase.LoadAllAssetsAtPath(ModelsFolder + "/" + kv.Value).OfType<Mesh>()) xmas[m.name] = m;
                if (xmas.Count == 0) { report.AppendLine($"  missing {ModelsFolder}/{kv.Value} (run xmas_models.py)"); continue; }
                foreach (var m in AssetDatabase.LoadAllAssetsAtPath(kv.Key).OfType<Mesh>())
                    if (xmas.TryGetValue(m.name, out var twin)) map[m] = twin;
            }
            return map;
        }

        /// <summary>
        /// Parts in the used prefabs that wear a material but aren't pumpkins becoming snowballs (the kept prefabs'
        /// pumpkins count: they stay pumpkins).
        /// </summary>
        private static int CountOtherUsers(Material m, List<string> used, Dictionary<Mesh, Mesh> twins)
        {
            int n = 0;
            foreach (var path in used)
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go == null) continue;
                bool kept = Keep.Any(k => path.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0);
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                    if (r.sharedMaterials.Contains(m) && (kept || !(MeshOf(r, out _) is Mesh mesh && twins.ContainsKey(mesh)))) n++;
            }
            return n;
        }

        // ---------------------------------------------------------------- 2 pine tree

        private const string TreePrefab = "Assets/Prefabs/Items/Breakable/Pumpkin_Tree.prefab";
        private const string TreeModel = "Assets/Models/Bedroom_Stuffs/Pumpkin_Tree.fbx";
        private const string TreeMeshName = "Pumpkin_Tree";
        private const string TreeGrowClip = "Pumpkin_Tree_Grow";
        private const string TreeSlots = "Pumpkin_Tree_Armature/Bone/Pumpkin_Spawn"; // the pumpkin slots' parent
        private const string PineFbx = "Pine_Tree.fbx";
        private const string PineMeshPath = ModelsFolder + "/Pine_Tree.asset";
        private const string PineSlotsJson = "Exports/Xmas/tools/pine_slots.json";   // written by xmas_models.py
        private const string ConeFbx = "Pine_Cone.fbx";
        private const string ConePrefab = "Assets/Prefabs/Items/Breakable/Pumpkin_On_Tree.prefab";
        private const string GrowingPrefab = "Assets/Prefabs/Items/Breakable/pumpkin_growing.prefab";
        private const string PineNote = "Pine Tree";
        // Pine_Tree.fbx's parts: the bark's submesh (0) and the leaves' (1: the branches with their lights, which
        // SeedTreeLeaves copies for extra seed pieces). The star moves as one piece.
        private static readonly string[] PineBark = { "Pine_Tree_Trunk", "Pine_Tree_Snow", "Pine_Tree_Star" };
        private static readonly string[] PineLeaves = { "Pine_Tree_Fronds" };
        private const string PineRigid = "Pine_Tree_Star";

        [Serializable] private class PineSlot { public string name; public float x, y, z, moved; }
        [Serializable] private class PineSlotList { public PineSlot[] slots; }

        [MenuItem(MenuRoot + "2 Pine Tree", false, 41)]
        private static void PineTreeMenu() => PineTree(false);

        /// <summary>
        /// 2 Pine Tree (user, 2026-12-07: "Pine tree in place of Pumpkin_Tree; pine cones in place of Pumpkin_On_Tree").
        /// The rooftop's tree becomes a snowy pine with lights and baubles on the old tree's bones (BuildPineMesh: it grows
        /// out of the floor as the old tree did, and extra seed pieces give it extra branches), both its materials the
        /// palette, its culling box fitted to the taller pine, and its 16 pumpkin slots moved onto the branch tips that
        /// hold no light (pine_slots.json from xmas_models.py). The throwable pumpkin (Pumpkin_On_Tree: grown on the
        /// tree, dropped by broken furniture) and the growing one become a pine cone with a holly sprig; the cone keeps a
        /// convex mesh collider (user rule): its own. Their broken pieces (pumpkin_2_Drop) are snow chunks (1 Snowballs).
        /// Re-runnable. DryRun: only reports.
        /// </summary>
        public static string PineTree(bool dryRun)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            if (ThemeMenu.Current != ThemeState.Halloween) return Log("switch to Halloween first (Theme > Halloween).");
            var report = new StringBuilder($"{Tag} 2 Pine Tree{(dryRun ? " (dry run)" : "")}:\n");
            Material palette;
            if (!dryRun)
            {
                PrepareImports(report);
                palette = PaletteMaterial();
            }
            else palette = AssetDatabase.LoadAssetAtPath<Material>(PaletteMatPath);

            var tips = ReadPineSlots(report);
            var pine = BuildPineMesh(report, !dryRun, tips, out var aabb, out var slotLocal);
            var plans = new List<(string prefab, List<ThemeSwap> specs)>();
            try
            {
                // The tree: the pine, the palette on both slots, the culling box, the slots on the branch tips.
                var treeAsset = AssetDatabase.LoadAssetAtPath<GameObject>(TreePrefab);
                var smr = treeAsset != null ? treeAsset.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                    .FirstOrDefault(s => s.sharedMesh != null && s.sharedMesh.name == TreeMeshName) : null;
                if (pine != null && smr != null)
                {
                    var specs = new List<ThemeSwap>();
                    string part = ThemeMenu.PathOf(smr.transform, treeAsset.transform);
                    specs.Add(Spec(part, "SkinnedMeshRenderer", "m_Mesh", ThemeValueKind.Object, pine, 0f, PineNote + ": the pine"));
                    for (int i = 0; i < smr.sharedMaterials.Length; i++)
                        specs.Add(Spec(part, "Renderer", $"m_Materials.Array.data[{i}]", ThemeValueKind.Object, palette, 0f, PineNote + ": the palette"));
                    for (int a = 0; a < 3; a++)
                    {
                        string ax = "xyz"[a].ToString();
                        specs.Add(Spec(part, "SkinnedMeshRenderer", "m_AABB.m_Center." + ax, ThemeValueKind.Float, null, aabb.center[a], PineNote + ": culling box"));
                        specs.Add(Spec(part, "SkinnedMeshRenderer", "m_AABB.m_Extent." + ax, ThemeValueKind.Float, null, aabb.extents[a], PineNote + ": culling box"));
                    }
                    foreach (var kv in slotLocal.OrderBy(kv => kv.Key))
                        for (int a = 0; a < 3; a++)
                            specs.Add(Spec(TreeSlots + "/" + kv.Key, "Transform", "m_LocalPosition." + "xyz"[a], ThemeValueKind.Float, null, kv.Value[a], PineNote + ": a cone slot on a branch tip"));
                    plans.Add((TreePrefab, specs));
                }
                else report.AppendLine("  tree: no pine mesh or no skinned " + TreeMeshName + " in " + TreePrefab + ": not swapped");

                // The pumpkins: the pine cone (the thrown one keeps a convex collider, the cone's own) and the growing one.
                var cones = new Dictionary<string, Mesh>();
                foreach (var m in AssetDatabase.LoadAllAssetsAtPath(ModelsFolder + "/" + ConeFbx).OfType<Mesh>()) cones[m.name] = m;
                if (cones.Count == 0) report.AppendLine($"  missing {ModelsFolder}/{ConeFbx} (run xmas_models.py --parts cone)");
                foreach (var (prefab, meshName, colliderName) in new[] { (ConePrefab, "pumpkin_1", "pumpkin_1_collider"), (GrowingPrefab, "pumpkin_growing", (string)null) })
                {
                    var asset = AssetDatabase.LoadAssetAtPath<GameObject>(prefab);
                    if (asset == null || !cones.TryGetValue(meshName, out var cone)) continue;
                    var specs = new List<ThemeSwap>();
                    foreach (var mf in asset.GetComponentsInChildren<MeshFilter>(true))
                    {
                        if (mf.sharedMesh == null || mf.sharedMesh.name != meshName) continue;
                        string part = ThemeMenu.PathOf(mf.transform, asset.transform);
                        specs.Add(Spec(part, "MeshFilter", "m_Mesh", ThemeValueKind.Object, cone, 0f, PineNote + ": pine cone"));
                        if (mf.TryGetComponent(out Renderer r))
                            for (int i = 0; i < r.sharedMaterials.Length; i++)
                                specs.Add(Spec(part, "Renderer", $"m_Materials.Array.data[{i}]", ThemeValueKind.Object, palette, 0f, PineNote + ": pine cone"));
                    }
                    if (colliderName != null && cones.TryGetValue(colliderName, out var coneCollider))
                        foreach (var mc in asset.GetComponentsInChildren<MeshCollider>(true))
                            if (mc.sharedMesh != null && mc.sharedMesh.name == colliderName)
                                specs.Add(Spec(ThemeMenu.PathOf(mc.transform, asset.transform), "MeshCollider", "m_Mesh", ThemeValueKind.Object, coneCollider, 0f, PineNote + ": pine cone collider (convex)"));
                    if (specs.Count > 0) plans.Add((prefab, specs));
                    else report.AppendLine($"  {prefab}: no {meshName} mesh found, not swapped");
                }

                int rows = plans.Sum(p => p.specs.Count);
                report.AppendLine($"  {rows} rows in {plans.Count} prefabs:");
                foreach (var p in plans) report.AppendLine($"    {p.prefab}: {p.specs.Count}");
                if (!dryRun)
                {
                    var pack = ThemeMenu.Pack(ThemeState.Christmas);
                    var want = new HashSet<string>(plans.SelectMany(p => p.specs.Select(s => Key(AssetDatabase.LoadAssetAtPath<GameObject>(p.prefab), s.path, s.component, s.property))));
                    var old = pack.swaps.Where(r => r.note != null && r.note.StartsWith(PineNote) && !want.Contains(Key(r.asset, r.path, r.component, r.property))).ToList();
                    if (old.Count > 0) report.AppendLine($"  {ThemeMenu.RemoveRows(pack, old)} old rows dropped.");
                    foreach (var p in plans) ThemeMenu.SetRows(pack, p.prefab, p.specs);
                    EditorUtility.SetDirty(pack);
                    AssetDatabase.SaveAssets();
                    report.AppendLine($"  The Christmas pack has {pack.swaps.Count} rows now. Theme > Christmas puts them on.");
                }
            }
            finally
            {
                if (pine != null && !AssetDatabase.Contains(pine)) Object.DestroyImmediate(pine); // a dry run's
            }
            Debug.Log(report.ToString());
            return report.ToString();
        }

        // The branch tips that hold the slots' cones (prefab space, the tree grown), by slot name.
        private static Dictionary<string, Vector3> ReadPineSlots(StringBuilder report)
        {
            var map = new Dictionary<string, Vector3>();
            string file = Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? "", PineSlotsJson);
            if (!File.Exists(file))
            {
                report.AppendLine($"  no {PineSlotsJson} (run xmas_models.py --parts pine): the pumpkin slots stay where they are");
                return map;
            }
            var list = JsonUtility.FromJson<PineSlotList>(File.ReadAllText(file));
            if (list?.slots == null) return map;
            foreach (var s in list.slots)
                if (!string.IsNullOrEmpty(s.name)) map[s.name] = new Vector3(s.x, s.y, s.z);
            if (list.slots.Length > 0)
            {
                float near = list.slots.Min(s => s.moved), far = list.slots.Max(s => s.moved);
                report.AppendLine($"  {map.Count} pumpkin slots onto branch tips ({near:0.00}-{far:0.00} m from where they were)");
            }
            return map;
        }

        /// <summary>
        /// Pine_Tree: the pine for the rooftop's Pumpkin_Tree. Pine_Tree.fbx's parts were modelled on the grown tree (the
        /// prefab's space at the end of its grow clip). Each corner takes the bone weights of the old tree's corners
        /// nearest to it there (the star as one piece) and is put back through those bones' grown pose into the old bind
        /// pose: grown, the tree shows the pine as modelled, and the grow clip grows it out of the floor as it grew the
        /// old tree. Submesh 0 = trunk, snow and star; 1 = the branches with their lights (the leaves). Also gives the
        /// culling box round the grown pine (root bone space) and the slots' new places (the given tips, in their
        /// parent's space). Save: written to Models/Pine_Tree.asset, named as the old mesh (else a temporary mesh).
        /// </summary>
        public static Mesh BuildPineMesh(StringBuilder report, bool save, Dictionary<string, Vector3> tips, out Bounds aabb, out Dictionary<string, Vector3> slotLocal)
        {
            aabb = default;
            slotLocal = new Dictionary<string, Vector3>();
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(PineMeshPath);
            var src = AssetDatabase.LoadAllAssetsAtPath(TreeModel).OfType<Mesh>().FirstOrDefault(m => m.name == TreeMeshName);
            var parts = new Dictionary<string, Mesh>();
            foreach (var m in AssetDatabase.LoadAllAssetsAtPath(ModelsFolder + "/" + PineFbx).OfType<Mesh>()) parts[m.name] = m;
            var missing = PineBark.Concat(PineLeaves).Where(n => !parts.ContainsKey(n)).ToList();
            if (src == null || missing.Count > 0)
            {
                report.AppendLine("  pine: " + (src == null ? TreeModel + " (" + TreeMeshName + ")" : string.Join(", ", missing)) + " missing, skipped");
                return existing;
            }
            var root = PrefabUtility.LoadPrefabContents(TreePrefab);
            try
            {
                root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                root.transform.localScale = Vector3.one;
                var smr = root.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(s => s.sharedMesh != null && s.sharedMesh.name == TreeMeshName);
                var animator = root.GetComponent<Animator>();
                var clip = animator != null && animator.runtimeAnimatorController != null
                    ? animator.runtimeAnimatorController.animationClips.FirstOrDefault(c => c.name == TreeGrowClip) : null;
                if (smr == null || smr.rootBone == null || clip == null)
                {
                    report.AppendLine("  pine: the tree's skinned mesh, root bone or " + TreeGrowClip + " clip is missing, skipped");
                    return existing;
                }
                clip.SampleAnimation(root, clip.length); // grown, as the pine was modelled on it
                var bones = smr.bones;
                var bind = src.bindposes;
                if (bones.Length != bind.Length || bones.Any(b => b == null))
                {
                    report.AppendLine("  pine: the tree's bones don't match its mesh, skipped");
                    return existing;
                }
                var pose = new Matrix4x4[bones.Length];
                for (int b = 0; b < bones.Length; b++) pose[b] = bones[b].localToWorldMatrix * bind[b];

                // The old tree as it stands grown.
                var ov = src.vertices;
                var ow = src.boneWeights;
                if (ov.Length == 0 || ow.Length != ov.Length) throw new InvalidOperationException("Can't read the old tree's corners or bone weights (Read/Write).");
                var grown = new Vector3[ov.Length];
                for (int i = 0; i < ov.Length; i++) grown[i] = Blend(pose, ow[i]).MultiplyPoint3x4(ov[i]);

                // Each corner's blend of the K nearest old corners (closer counts more).
                const int K = 6;
                var bestD = new float[K];
                var bestI = new int[K];
                Dictionary<int, float> Near(Vector3 p)
                {
                    for (int k = 0; k < K; k++) { bestD[k] = float.MaxValue; bestI[k] = -1; }
                    for (int j = 0; j < grown.Length; j++)
                    {
                        float d = (grown[j] - p).sqrMagnitude;
                        if (d >= bestD[K - 1]) continue;
                        int at = K - 1;
                        while (at > 0 && bestD[at - 1] > d) { bestD[at] = bestD[at - 1]; bestI[at] = bestI[at - 1]; at--; }
                        bestD[at] = d; bestI[at] = j;
                    }
                    var acc = new Dictionary<int, float>();
                    for (int k = 0; k < K && bestI[k] >= 0; k++) AddWeights(acc, ow[bestI[k]], 1f / (bestD[k] + 1e-4f));
                    return acc;
                }

                var V = new List<Vector3>(); var N = new List<Vector3>(); var U = new List<Vector2>(); var W = new List<BoneWeight>();
                var sub0 = new List<int>(); var sub1 = new List<int>();
                var share = new Dictionary<int, float>();
                float worst = 0f;
                foreach (string name in PineBark.Concat(PineLeaves))
                {
                    var part = parts[name];
                    var pv = part.vertices; var pn = part.normals; var pu = part.uv; var ptri = part.GetTriangles(0);
                    var weights = new BoneWeight[pv.Length];
                    if (name == PineRigid)
                    {
                        var all = new Dictionary<int, float>();
                        foreach (var p in pv)
                        {
                            var acc = Near(p);
                            float total = acc.Values.Sum();
                            foreach (var kv in acc) all[kv.Key] = (all.TryGetValue(kv.Key, out float x) ? x : 0f) + kv.Value / total;
                        }
                        var one = TopFour(all);
                        for (int i = 0; i < pv.Length; i++) weights[i] = one;
                    }
                    else
                        for (int i = 0; i < pv.Length; i++) weights[i] = TopFour(Near(pv[i]));
                    int start = V.Count;
                    for (int i = 0; i < pv.Length; i++)
                    {
                        var m = Blend(pose, weights[i]);
                        var inv = m.inverse;
                        var v = inv.MultiplyPoint3x4(pv[i]);
                        worst = Mathf.Max(worst, (m.MultiplyPoint3x4(v) - pv[i]).magnitude);
                        V.Add(v);
                        N.Add(pn.Length == pv.Length ? inv.MultiplyVector(pn[i]).normalized : Vector3.up); // skinning turns it back
                        U.Add(pu.Length == pv.Length ? pu[i] : Vector2.zero);
                        W.Add(weights[i]);
                        AddWeights(share, weights[i], 1f);
                    }
                    var into = PineLeaves.Contains(name) ? sub1 : sub0;
                    foreach (int i in ptri) into.Add(start + i);
                }

                // The culling box: the grown pine in the root bone's space, with a little room.
                var toRoot = smr.rootBone.worldToLocalMatrix;
                Vector3 lo = Vector3.one * float.MaxValue, hi = -lo;
                foreach (string name in PineBark.Concat(PineLeaves))
                    foreach (var p in parts[name].vertices)
                    {
                        var q = toRoot.MultiplyPoint3x4(p);
                        lo = Vector3.Min(lo, q);
                        hi = Vector3.Max(hi, q);
                    }
                aabb = new Bounds((lo + hi) * 0.5f, hi - lo);
                aabb.Expand(aabb.size * 0.08f);

                // The slots: the tips in their parent's space (the grown pose).
                var spawn = ThemeMenu.FindPart(root.transform, TreeSlots);
                if (spawn != null)
                    foreach (var kv in tips)
                    {
                        if (spawn.Find(kv.Key) == null) { report.AppendLine("  pine: no slot " + kv.Key + " under " + TreeSlots); continue; }
                        slotLocal[kv.Key] = spawn.worldToLocalMatrix.MultiplyPoint3x4(kv.Value);
                    }
                else if (tips.Count > 0) report.AppendLine("  pine: no " + TreeSlots + ": the slots stay");

                var mesh = save && existing != null ? existing : new Mesh();
                bool create = save && existing == null;
                mesh.Clear();
                mesh.indexFormat = V.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
                mesh.SetVertices(V); mesh.SetNormals(N); mesh.SetUVs(0, U);
                mesh.boneWeights = W.ToArray();
                mesh.bindposes = bind;
                mesh.subMeshCount = 2;
                mesh.SetTriangles(sub0, 0);
                mesh.SetTriangles(sub1, 1);
                mesh.RecalculateBounds();
                if (create) AssetDatabase.CreateAsset(mesh, PineMeshPath);
                mesh.name = TreeMeshName; // CreateAsset names it after the file
                if (save)
                {
                    EditorUtility.SetDirty(mesh);
                    AssetDatabase.SaveAssetIfDirty(mesh);
                }
                float sum = share.Values.Sum();
                report.AppendLine($"  pine: {V.Count} corners, {(sub0.Count + sub1.Count) / 3} triangles ({sub1.Count / 3} on the branches) on the old bones " +
                                  string.Join("/", share.OrderByDescending(kv => kv.Value).Select(kv => bones[kv.Key].name + " " + Mathf.RoundToInt(kv.Value / sum * 100f) + "%")) +
                                  $" (round trip off by {worst * 1000f:0.###} mm); culling box {aabb.center.ToString("F3")} +- {aabb.extents.ToString("F3")} in {smr.rootBone.name}'s space");
                return mesh;
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        // A corner's skinning matrix: its bones' matrices (bone x bind pose) blended by its weights, as Unity skins.
        private static Matrix4x4 Blend(Matrix4x4[] pose, BoneWeight w)
        {
            var m = new Matrix4x4();
            void Add(int bone, float weight)
            {
                if (weight <= 0f) return;
                var b = pose[bone];
                for (int e = 0; e < 16; e++) m[e] += b[e] * weight;
            }
            Add(w.boneIndex0, w.weight0); Add(w.boneIndex1, w.weight1); Add(w.boneIndex2, w.weight2); Add(w.boneIndex3, w.weight3);
            return m;
        }

        // ---------------------------------------------------------------- 3 snow bugs

        private const string BugNote = "Snow Bugs";
        private const string BugTextures = "Assets/Themes/Christmas/Textures/Bugs";
        private static readonly string[] BugNames = { "Spider", "Cockroach", "Bee" };
        private static readonly string[] BugLooks = { "", "_Green", "_Ghost" }; // normal bugs; small, fat, boss; ghosts
        private static readonly string[] TexturePlatforms = { "Standalone", "Android" };

        [MenuItem(MenuRoot + "3 Snow Bugs", false, 42)]
        private static void SnowBugsMenu() => SnowBugs(false);

        /// <summary>Adds the snow bug rows (DryRun: only reports). Returns the report.</summary>
        public static string SnowBugs(bool dryRun)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            if (ThemeMenu.Current != ThemeState.Halloween) return Log("switch to Halloween first (Theme > Halloween).");
            var report = new StringBuilder($"{Tag} 3 Snow Bugs{(dryRun ? " (dry run)" : "")}:\n");
            var plan = new List<(Material mat, Texture2D tex)>();
            foreach (var bug in BugNames)
                foreach (var look in BugLooks)
                {
                    string matPath = $"Assets/Materials/{bug}_Smol_Pumpkin{look}_Mat.mat";
                    string srcPath = $"Assets/M_Textures/{bug}_Smol/{bug}_Enemy_Pumpkin{look}_Color.png";
                    string texPath = $"{BugTextures}/{bug}_Enemy_Pumpkin{look}_Color_Xmas.png";
                    var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                    if (mat == null) { report.AppendLine("  missing " + matPath); continue; }
                    if (!dryRun && CopyTextureSettings(srcPath, texPath)) report.AppendLine("  import settings: " + Path.GetFileName(texPath));
                    var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
                    if (tex == null) { report.AppendLine($"  missing {texPath} (run snow_bugs.py --write)"); continue; }
                    plan.Add((mat, tex));
                    report.AppendLine($"  {mat.name}: {tex.name}");
                }
            if (!dryRun)
            {
                var pack = ThemeMenu.Pack(ThemeState.Christmas);
                var want = new HashSet<Material>(plan.Select(p => p.mat));
                var old = pack.swaps.Where(r => r.note != null && r.note.StartsWith(BugNote) && !(r.asset is Material m && want.Contains(m))).ToList();
                if (old.Count > 0) report.AppendLine($"  {ThemeMenu.RemoveRows(pack, old)} old rows dropped.");
                foreach (var (mat, tex) in plan) ThemeMenu.SetTexture(pack, mat, "_BaseMap", tex, BugNote + ": " + mat.name);
                EditorUtility.SetDirty(pack);
                AssetDatabase.SaveAssets();
                report.AppendLine($"  The Christmas pack has {pack.swaps.Count} rows now. Theme > Christmas puts them on.");
            }
            Debug.Log(report.ToString());
            return report.ToString();
        }

        // ---------------------------------------------------------------- 4 prints

        private const string PrintsNote = "Prints";
        public const string AtlasXmasPng = TexturesFolder + "/Furniture/Bedroom_Furniture_Set1_AlbedoTransparency_Xmas.png";
        public const string AtlasXmasMatPath = MaterialsFolder + "/Bedroom_Set_1_Mat_Xmas.mat";

        // The parts that show the furniture atlas's prints as pictures (UV-checked 2026-12-08: each one samples only its
        // own print's repainted texels). Part "" = the root; null = every part of the prefab that wears the atlas.
        // Everything else on the atlas (the boxing ropes, broken pieces, book pages, the gate's metal beds...) borrows
        // colours from these prints and keeps the Halloween atlas.
        private static readonly (string prefab, string part)[] PrintParts =
        {
            ("Assets/Prefabs/Items/Deco/Picture_Hang_1.prefab", null),            // the 3 paintings (and the jigsaw's)
            ("Assets/Prefabs/Items/Deco/Picture_Hang_1_Broken.prefab", null),
            ("Assets/Prefabs/Items/Deco/Picture_Hang_2.prefab", null),
            ("Assets/Prefabs/Items/Deco/Picture_Hang_2_Broken.prefab", null),
            ("Assets/Prefabs/Items/Deco/Picture_Hang_3.prefab", null),
            ("Assets/Prefabs/Items/Deco/Picture_Hang_3_Broken.prefab", null),
            ("Assets/Prefabs/BedRoom/Bedroom_Matt.prefab", ""),                    // the round rug
            ("Assets/Prefabs/Items/Breakable/Bedroom_Book_1.prefab", ""),          // NOEL
            ("Assets/Prefabs/Items/Breakable/Bedroom_Book_2.prefab", ""),          // SNOW: FRIEND OR FOE?
            ("Assets/Prefabs/Items/Breakable/Bedroom_Book_3.prefab", ""),          // the snowman book
            ("Assets/Prefabs/Items/Breakable/Pumpkin_2.prefab", "Jiggle/pumpkin_2/Sleeping_Hat"),
            ("Assets/Prefabs/Items/Breakable/Pumpkin_2_Chaos.prefab", "Jiggle/pumpkin_2/Sleeping_Hat"),
            ("Assets/Prefabs/Lair/Lair_Bed.prefab", "Bedroom_Bed_Sheet"),         // the bedding (its webs and egg sacs stay)
            ("Assets/Prefabs/Lair/Lair_Bed.prefab", "Bedroom_Bed_Pillow"),
            ("Assets/Prefabs/Lair/Lair_Bed_Drop.prefab", "Bedroom_Bed_Sheet_Drop"),
            ("Assets/Prefabs/Weapon/Hammer_Pillow.prefab", ""),
            ("Assets/Prefabs/BedRoom/Bedroom_Bed.prefab", "Bedroom_Bed_Sheet"),    // not in the game now
            ("Assets/Prefabs/BedRoom/Bedroom_Bed.prefab", "Bedroom_Bed_Pillow"),
            ("Assets/Prefabs/Items/Broken_Stuffs/Bedroom_Bed_Drop.prefab", "Bedroom_Bed_Sheet_Drop"),
        };

        [MenuItem(MenuRoot + "4 Prints", false, 43)]
        private static void PrintsMenu() => Prints(false);

        /// <summary>Adds the print rows (DryRun: only reports). Returns the report.</summary>
        public static string Prints(bool dryRun)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            if (ThemeMenu.Current != ThemeState.Halloween) return Log("switch to Halloween first (Theme > Halloween).");
            var report = new StringBuilder($"{Tag} 4 Prints{(dryRun ? " (dry run)" : "")}:\n");
            var atlas = AssetDatabase.LoadAssetAtPath<Material>(AtlasMatPath);
            if (atlas == null) return Log("no " + AtlasMatPath);
            var xmas = dryRun ? AssetDatabase.LoadAssetAtPath<Material>(AtlasXmasMatPath) : AtlasXmasMaterial(atlas, report);
            if (!dryRun && xmas == null)
            {
                Debug.Log(report.ToString());
                return report.ToString();
            }

            // Slots another menu already swaps (e.g. a snowball's) stay that menu's.
            var pack = ThemeMenu.Pack(ThemeState.Christmas, !dryRun);
            var owned = new Dictionary<string, string>();
            if (pack != null)
                foreach (var r in pack.swaps)
                    if (r.note == null || !r.note.StartsWith(PrintsNote)) owned[Key(r.asset, r.path, r.component, r.property)] = r.note;

            var plans = new List<(string prefab, List<ThemeSwap> specs)>();
            foreach (var group in PrintParts.GroupBy(p => p.prefab))
            {
                string path = group.Key, name = Path.GetFileNameWithoutExtension(path);
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (asset == null) { report.AppendLine("  missing " + path); continue; }
                var specs = new List<ThemeSwap>();
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var renderers = new List<Renderer>();
                    foreach (var (_, part) in group)
                    {
                        if (part == null) { renderers.AddRange(root.GetComponentsInChildren<Renderer>(true)); continue; }
                        var t = ThemeMenu.FindPart(root.transform, part);
                        if (t != null && t.TryGetComponent(out Renderer one)) renderers.Add(one);
                        else report.AppendLine($"  {name}: no renderer at '{part}'");
                    }
                    foreach (var r in renderers.Distinct())
                    {
                        string part = ThemeMenu.PathOf(r.transform, root.transform);
                        var mats = r.sharedMaterials;
                        for (int i = 0; i < mats.Length; i++)
                        {
                            if (mats[i] != atlas) continue;
                            string prop = $"m_Materials.Array.data[{i}]", label = $"{name} {(part == "" ? "(root)" : part)} slot {i}";
                            if (!AuthoredHere(r, prop, out string from))
                            {
                                report.AppendLine($"  {label}: follows {from}");
                                continue;
                            }
                            if (owned.TryGetValue(Key(asset, part, "Renderer", prop), out string other))
                            {
                                report.AppendLine($"  {label}: already '{other}', left to it");
                                continue;
                            }
                            specs.Add(Spec(part, "Renderer", prop, ThemeValueKind.Object, xmas, 0f, PrintsNote + ": " + name));
                        }
                    }
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
                if (specs.Count > 0) plans.Add((path, specs));
                else report.AppendLine($"  {name}: no atlas slot to swap");
            }

            report.AppendLine($"  {plans.Sum(p => p.specs.Count)} rows in {plans.Count} prefabs:");
            foreach (var p in plans) report.AppendLine($"    {p.prefab}: {p.specs.Count}");
            if (!dryRun)
            {
                var want = new HashSet<string>(plans.SelectMany(p => p.specs.Select(s => Key(AssetDatabase.LoadAssetAtPath<GameObject>(p.prefab), s.path, s.component, s.property))));
                var old = pack.swaps.Where(r => r.note != null && r.note.StartsWith(PrintsNote) && !want.Contains(Key(r.asset, r.path, r.component, r.property))).ToList();
                if (old.Count > 0) report.AppendLine($"  {ThemeMenu.RemoveRows(pack, old)} old rows dropped.");
                foreach (var p in plans) ThemeMenu.SetRows(pack, p.prefab, p.specs);
                EditorUtility.SetDirty(pack);
                AssetDatabase.SaveAssets();
                report.AppendLine($"  The Christmas pack has {pack.swaps.Count} rows now. Theme > Christmas puts them on.");
            }
            Debug.Log(report.ToString());
            return report.ToString();
        }

        /// <summary>
        /// Bedroom_Set_1_Mat_Xmas: the furniture atlas material (all its settings, copied again on every run) wearing the
        /// Christmas copy of the atlas wherever it wore the atlas. The normal and gloss maps stay (flat under the prints).
        /// The atlas copy comes from Exports/Xmas/tools: xmas_paintings.py (Blender), compose_paintings.py --atlas, then
        /// xmas_prints.py.
        /// </summary>
        public static Material AtlasXmasMaterial(Material atlas, StringBuilder report)
        {
            if (AssetImporter.GetAtPath(AtlasXmasPng) == null && File.Exists(AtlasXmasPng)) AssetDatabase.Refresh();
            var halloween = atlas.GetTexture("_BaseMap");
            if (halloween != null && CopyTextureSettings(AssetDatabase.GetAssetPath(halloween), AtlasXmasPng))
                report.AppendLine("  import settings: " + Path.GetFileName(AtlasXmasPng));
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(AtlasXmasPng);
            if (halloween == null || tex == null)
            {
                report.AppendLine($"  missing {AtlasXmasPng} (run compose_paintings.py --atlas, then xmas_prints.py)");
                return null;
            }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(AtlasXmasMatPath);
            bool create = mat == null;
            if (create)
            {
                if (!AssetDatabase.IsValidFolder(MaterialsFolder)) AssetDatabase.CreateFolder(Folder, "Materials");
                mat = new Material(atlas) { name = Path.GetFileNameWithoutExtension(AtlasXmasMatPath) };
            }
            else
            {
                if (mat.shader != atlas.shader) mat.shader = atlas.shader;
                mat.CopyPropertiesFromMaterial(atlas); // values, keywords, queue and GI flags
            }
            foreach (var prop in mat.GetTexturePropertyNames())
                if (mat.HasProperty(prop) && mat.GetTexture(prop) == halloween) mat.SetTexture(prop, tex);
            if (create) AssetDatabase.CreateAsset(mat, AtlasXmasMatPath);
            else EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);
            report.AppendLine($"  {mat.name}: the atlas material with {tex.name}");
            return mat;
        }

        // ---------------------------------------------------------------- 5 rooms

        private const string RoomsNote = "Rooms";
        private const string WallTex = "Assets/M_Textures/Combos/Wall_Stylize_Set_1/";
        private const string RockTex = "Assets/M_Textures/Combos/Rock_Stylize_Set_1/";
        private const string RoomsTex = TexturesFolder + "/Rooms/";
        private const string RooftopTex = TexturesFolder + "/Rooftop/";

        // The kit rooms' wallpapers and the rooftop's stone, swapped on their materials (each one is only worn by its
        // room or the rooftop and their own broken pieces): material, shader property, the Halloween texture the
        // Christmas copy was painted from, the copy (Exports/Xmas/tools/xmas_rooms.py). The wallpapers' faint glow is
        // the wallpaper itself, so it changes too; the pit's and the lid's glow maps are painted.
        private static readonly (string mat, string prop, string from, string to)[] RoomTextures =
        {
            ("Assets/Materials/Bedroom_Wall_Spooky.mat", "_BaseMap", WallTex + "Bedroom_Wallpaper_Spooky.png", RoomsTex + "Bedroom_Wallpaper_Spooky_Xmas.png"),
            ("Assets/Materials/Bedroom_Wall_Spooky.mat", "_EmissionMap", WallTex + "Bedroom_Wallpaper_Spooky.png", RoomsTex + "Bedroom_Wallpaper_Spooky_Xmas.png"),
            ("Assets/Materials/Livingroom_Wall_Spooky.mat", "_BaseMap", WallTex + "Livingroom_Wallpaper_Spooky.png", RoomsTex + "Livingroom_Wallpaper_Spooky_Xmas.png"),
            ("Assets/Materials/Livingroom_Wall_Spooky.mat", "_EmissionMap", WallTex + "Livingroom_Wallpaper_Spooky.png", RoomsTex + "Livingroom_Wallpaper_Spooky_Xmas.png"),
            ("Assets/Materials/Livingroom_Wall_Spooky_Arm_End.mat", "_BaseMap", WallTex + "Livingroom_Wallpaper_Spooky.png", RoomsTex + "Livingroom_Wallpaper_Spooky_Xmas.png"),
            ("Assets/Materials/Rooftop_Cursed_Mat.mat", "_BaseMap", RockTex + "rooftop_cursed_albedo.png", RooftopTex + "rooftop_cursed_albedo_Xmas.png"),
            ("Assets/Materials/Rooftop_Pit_Cursed_Mat.mat", "_BaseMap", RockTex + "rooftop_pit_cursed_albedo.png", RooftopTex + "rooftop_pit_cursed_albedo_Xmas.png"),
            ("Assets/Materials/Rooftop_Pit_Cursed_Mat.mat", "_EmissionMap", RockTex + "rooftop_pit_cursed_emission.png", RooftopTex + "rooftop_pit_cursed_emission_Xmas.png"),
            ("Assets/Materials/Rooftop_Wall_Mat.mat", "_BaseMap", RockTex + "rooftop_wall_albedo.png", RooftopTex + "rooftop_wall_albedo_Xmas.png"),
            ("Assets/Materials/Rock_Floor_Lid_Mat.mat", "_BaseMap", "Assets/M_Textures/rooftop_lid_cursed_albedo.png", RooftopTex + "rooftop_lid_cursed_albedo_Xmas.png"),
            ("Assets/Materials/Rock_Floor_Lid_Mat.mat", "_EmissionMap", "Assets/M_Textures/rooftop_lid_cursed_emission.png", RooftopTex + "rooftop_lid_cursed_emission_Xmas.png"),
            // the bunting under the bedroom base's ceiling (only it wears this small copy of the furniture atlas)
            ("Assets/Materials/Bedroom_Bunting_Halloween.mat", "_BaseMap", "Assets/M_Textures/BedRoom_Set_1/NEW/Bedroom_Bunting_Halloween.png", RoomsTex + "Bedroom_Bunting_Xmas.png"),
        };

        // Colours on the same materials' neighbours: the running light round the rooftop lid (worn only by the two
        // rooftop bases) goes from purple to the frost blue of the pit's glow.
        private static readonly (string mat, string prop, Color to)[] RoomColours =
        {
            ("Assets/Data/Effects/Lid Running Light.mat", "_Color", new Color(0.225f, 0.465f, 0.75f, 1f)),
        };

        [MenuItem(MenuRoot + "5 Rooms", false, 44)]
        private static void RoomsMenu() => Rooms(false);

        /// <summary>Adds the room and rooftop texture rows (DryRun: only reports). Returns the report.</summary>
        public static string Rooms(bool dryRun) =>
            SwapOnMaterials("5 Rooms", RoomsNote, "xmas_rooms.py", RoomTextures, RoomColours, dryRun);

        // ---------------------------------------------------------------- 6 snow and sky

        private const string SkyNote = "Sky";

        // The night sky (the scene's skybox material; gate 3's valley has its own sky) and the tree's falling leaves
        // (a 2x2 sheet on a material only the tree wears), painted by Exports/Xmas/tools/xmas_sky.py. The falling snow
        // needs no rows: Game.Themes.ThemeSnowfall makes Resources/Themes/Xmas_Snowfall when the game is on Christmas.
        private static readonly (string mat, string prop, string from, string to)[] SkyTextures =
        {
            ("Assets/BallValley/Sky/Halloween_Skybox_Mat.mat", "_MainTex", "Assets/BallValley/Sky/Midnight_Sky.png", TexturesFolder + "/Sky/Midnight_Sky_Xmas.png"),
            ("Assets/Materials/Pumpkin_Leaf_Particle_Green_Mat.mat", "_BaseMap", "Assets/Images/pumpkin_leaves_green.png", TexturesFolder + "/Effects/Pine_Snowflakes_Xmas.png"),
        };

        // The skybox shader's horizon glow: its south colour is a Halloween ember red; on Christmas it's frost blue
        // like the other three sides (north, east, west stay).
        private static readonly (string mat, string prop, Color to)[] SkyColours =
        {
            ("Assets/BallValley/Sky/Halloween_Skybox_Mat.mat", "_GlowSouth", new Color(0.2f, 0.3f, 0.48f, 1f)),
        };

        [MenuItem(MenuRoot + "6 Snow and Sky", false, 45)]
        private static void SnowAndSkyMenu() => SnowAndSky(false);

        /// <summary>Adds the sky and tree-snowflake rows (DryRun: only reports). Returns the report.</summary>
        public static string SnowAndSky(bool dryRun)
        {
            string report = SwapOnMaterials("6 Snow and Sky", SkyNote, "xmas_sky.py", SkyTextures, SkyColours, dryRun);
            bool snow = Resources.Load<GameObject>(ThemeSnowfall.PrefabPath) != null;
            string line = snow ? $"  Falling snow: Resources/{ThemeSnowfall.PrefabPath} (made at runtime on Christmas)."
                               : $"  Falling snow: Resources/{ThemeSnowfall.PrefabPath} is missing!";
            Debug.Log(line);
            return report + line + "\n";
        }

        /// <summary>
        /// Adds rows that swap textures (and set colours) on material assets. Each texture row names the Halloween
        /// texture its copy was painted from; a material wearing something else is left alone. Rows of this note that
        /// the table no longer has are dropped (Halloween put back first).
        /// </summary>
        private static string SwapOnMaterials(string title, string note, string tool,
            (string mat, string prop, string from, string to)[] textures, (string mat, string prop, Color to)[] colourTable, bool dryRun)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            if (ThemeMenu.Current != ThemeState.Halloween) return Log("switch to Halloween first (Theme > Halloween).");
            var report = new StringBuilder($"{Tag} {title}{(dryRun ? " (dry run)" : "")}:\n");
            if (!dryRun && textures.Any(t => AssetImporter.GetAtPath(t.to) == null && File.Exists(t.to))) AssetDatabase.Refresh();
            var plan = new List<(Material mat, string prop, Texture2D tex)>();
            foreach (var (matPath, prop, from, to) in textures)
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null) { report.AppendLine("  missing " + matPath); continue; }
                if (!mat.HasProperty(prop)) { report.AppendLine($"  {mat.name}: no {prop}"); continue; }
                var now = mat.GetTexture(prop);
                string nowPath = now != null ? AssetDatabase.GetAssetPath(now) : "(none)";
                if (nowPath != from) { report.AppendLine($"  {mat.name} {prop}: wears {nowPath}, not {from}; left alone"); continue; }
                if (!dryRun && CopyTextureSettings(from, to)) report.AppendLine("  import settings: " + Path.GetFileName(to));
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(to);
                if (tex == null) { report.AppendLine($"  missing {to} (run Exports/Xmas/tools/{tool})"); continue; }
                plan.Add((mat, prop, tex));
                report.AppendLine($"  {mat.name} {prop}: {tex.name}");
            }
            var colours = new List<(Material mat, string prop, Color to)>();
            foreach (var (matPath, prop, to) in colourTable)
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null) { report.AppendLine("  missing " + matPath); continue; }
                if (!mat.HasProperty(prop)) { report.AppendLine($"  {mat.name}: no {prop}"); continue; }
                colours.Add((mat, prop, to));
                report.AppendLine($"  {mat.name} {prop}: {mat.GetColor(prop)} -> {to}");
            }
            if (!dryRun)
            {
                var pack = ThemeMenu.Pack(ThemeState.Christmas);
                var want = new HashSet<(Object, string)>(plan.Select(p => ((Object)p.mat, p.prop)).Concat(colours.Select(c => ((Object)c.mat, c.prop))));
                bool Wanted(ThemeSwap r) => want.Contains((r.asset, r.property)) || (r.property == "_MainTex" && want.Contains((r.asset, "_BaseMap")));
                var old = pack.swaps.Where(r => r.note != null && r.note.StartsWith(note + ":") && !Wanted(r)).ToList();
                if (old.Count > 0) report.AppendLine($"  {ThemeMenu.RemoveRows(pack, old)} old rows dropped.");
                foreach (var (mat, prop, tex) in plan) ThemeMenu.SetTexture(pack, mat, prop, tex, note + ": " + mat.name);
                foreach (var (mat, prop, to) in colours)
                    ThemeMenu.SetOnAsset(pack, mat, prop, ThemeValueKind.Color, null, themeColor: to, note: note + ": " + mat.name);
                EditorUtility.SetDirty(pack);
                AssetDatabase.SaveAssets();
                report.AppendLine($"  The Christmas pack has {pack.swaps.Count} rows now. Theme > Christmas puts them on.");
            }
            Debug.Log(report.ToString());
            return report.ToString();
        }

        /// <summary>
        /// Gives a Christmas texture copy the import settings of the Halloween texture it was painted from (type, colour
        /// space, mipmaps, filtering, size and compression, and the platform overrides such as Android's 1024).
        /// Reimports only when something differs. True when it changed anything.
        /// </summary>
        private static bool CopyTextureSettings(string fromPath, string toPath)
        {
            if (AssetImporter.GetAtPath(fromPath) is not TextureImporter from || AssetImporter.GetAtPath(toPath) is not TextureImporter to) return false;
            string Key(TextureImporter ti)
            {
                var k = new StringBuilder();
                k.Append(ti.textureType).Append('|').Append(ti.sRGBTexture).Append('|').Append(ti.mipmapEnabled).Append('|')
                    .Append(ti.filterMode).Append('|').Append(ti.wrapMode).Append('|').Append(ti.anisoLevel).Append('|')
                    .Append(ti.alphaSource).Append('|').Append(ti.alphaIsTransparency).Append('|').Append(ti.maxTextureSize).Append('|')
                    .Append(ti.textureCompression).Append('|').Append(ti.crunchedCompression).Append('|').Append(ti.compressionQuality)
                    .Append('|').Append(ti.streamingMipmaps);
                foreach (var name in TexturePlatforms)
                {
                    var p = ti.GetPlatformTextureSettings(name);
                    k.Append('|').Append(name).Append(p.overridden).Append(p.maxTextureSize).Append(p.format).Append(p.textureCompression)
                        .Append(p.compressionQuality).Append(p.crunchedCompression);
                }
                return k.ToString();
            }
            if (Key(from) == Key(to)) return false;
            var settings = new TextureImporterSettings();
            from.ReadTextureSettings(settings);
            to.SetTextureSettings(settings);
            to.maxTextureSize = from.maxTextureSize;
            to.textureCompression = from.textureCompression;
            to.crunchedCompression = from.crunchedCompression;
            to.compressionQuality = from.compressionQuality;
            to.streamingMipmaps = from.streamingMipmaps;
            foreach (var name in TexturePlatforms)
            {
                var p = from.GetPlatformTextureSettings(name);
                p.name = name;
                to.SetPlatformTextureSettings(p);
            }
            to.SaveAndReimport();
            return true;
        }

        // ---------------------------------------------------------------- 7 decor

        private const string DecorNote = "Decor";
        public const string DecorFolder = Folder + "/Decor";
        private const string DecorFbx = "Xmas_Decor.fbx";
        private const string BedroomKit = "Assets/Prefabs/Bases/Bedroom_Kit_Base.prefab";
        private const string LivingKit = "Assets/Prefabs/Bases/Livingroom_Kit_Base.prefab";
        private const string RooftopBase = "Assets/Prefabs/Bases/Rooftop_Base_Z.prefab";
        private const string RooftopBone = "Rooftop_Base_Z_Armature/Bone.000";
        private const float LightsY = 2.84f;   // the strings' wire: just under the bedroom ceilings' rim (2.87 m)
        private const float GarlandY = 2.76f;
        private const float OffWall = 0.004f;  // a decoration's back off the wall

        // The decorations: meshes in Models/Xmas_Decor.fbx (xmas_models.py --parts decor), each a prefab in
        // Themes/Christmas/Decor wearing the palette, no collider, with a ThemeDecor marker. A wall piece's front is its
        // +Z and its origin on the wall; a floor piece stands at y 0.
        private static readonly string[] DecorPieces =
        {
            "Xmas_Lights", "Xmas_Lights_1p5", "Xmas_Lights_0p75", "Xmas_Garland", "Xmas_Wreath", "Xmas_Stockings",
            "Xmas_Candy_Cane", "Xmas_Small_Tree", "Xmas_Gifts",
        };

        // The kit rooms: the wall pieces (by place under the set) with a string of lights along the top, the string as
        // long as the piece (3, 1.5 or 0.75 m).
        private static readonly (string kit, string set, int[] walls)[] KitLights =
        {
            (BedroomKit, "Mini", new[] { 1, 2, 3, 5, 6, 7, 9, 10, 11, 13, 14 }),
            (BedroomKit, "Big", new[] { 1, 2, 3, 4, 7, 8, 10, 11, 12, 14, 15, 16 }),
            (LivingKit, "Living", new[] { 0, 1, 2, 3, 4, 6, 7, 9, 10, 11, 12 }),
            (LivingKit, "Play", new[] { 2, 3, 7, 8, 12, 13, 17, 18 }),
        };

        // ...and the other wall pieces: piece, wall, where along the wall (x on a north or south wall, z on an east or
        // west one, in the kit's space; NaN = the wall piece's middle) and how high. The spider-lair decor (webs, egg
        // sacs, bug holes) stays; these keep clear of it and of the shelves, pictures and banners hung on the walls.
        private static readonly (string kit, string set, int wall, string piece, float along, float y)[] KitSpots =
        {
            (BedroomKit, "Mini", 15, "Xmas_Garland", float.NaN, GarlandY),
            (BedroomKit, "Mini", 2, "Xmas_Wreath", 0f, 2.0f),
            (BedroomKit, "Mini", 13, "Xmas_Stockings", -2.0f, 1.70f),
            (BedroomKit, "Big", 6, "Xmas_Garland", float.NaN, GarlandY),
            (BedroomKit, "Big", 3, "Xmas_Wreath", 0.8f, 2.0f),
            (BedroomKit, "Big", 12, "Xmas_Stockings", -2.0f, 1.50f),
            (LivingKit, "Living", 5, "Xmas_Garland", float.NaN, GarlandY),
            (LivingKit, "Living", 8, "Xmas_Garland", float.NaN, GarlandY),
            (LivingKit, "Living", 1, "Xmas_Wreath", -0.3f, 2.15f),
            (LivingKit, "Living", 1, "Xmas_Stockings", -0.3f, 1.45f),
        };

        // The rooftop, on its root bone (which carries the battlements and the pebbles), placed where the rooftop stands
        // once it has come: a candy cane on each of the 4 corner blocks round the square the player stands in, turned so
        // its hook curls to the left as seen from the middle (a hook pointing at the middle looks like a plain pole),
        // and the little tree with its gifts in the north arm, past the square.
        private static readonly (string name, string piece, Vector3 at, float yaw, float scale)[] RooftopSpots =
        {
            ("Xmas_Candy_Cane_NW", "Xmas_Candy_Cane", new Vector3(-6.15f, 1.28f, 6.15f), 135f, 1.3f),
            ("Xmas_Candy_Cane_NE", "Xmas_Candy_Cane", new Vector3(6.15f, 1.36f, 6.15f), -135f, 1.3f),
            ("Xmas_Candy_Cane_SE", "Xmas_Candy_Cane", new Vector3(6.15f, 1.36f, -6.15f), -45f, 1.3f),
            ("Xmas_Candy_Cane_SW", "Xmas_Candy_Cane", new Vector3(-6.15f, 1.28f, -6.15f), 45f, 1.3f),
            ("Xmas_Small_Tree", "Xmas_Small_Tree", new Vector3(-4.6f, 0.02f, 9.2f), 0f, 1.3f),
            ("Xmas_Gifts", "Xmas_Gifts", new Vector3(-4.3f, 0.02f, 8.25f), 200f, 1.3f),
        };

        // One decoration to place: under Parent (a path in its prefab), named Name, an instance of Piece's prefab.
        private sealed class DecorSpot
        {
            public string parent, name, piece, label;
            public Vector3 pos, scale;
            public Quaternion rot;
        }

        [MenuItem(MenuRoot + "7 Decor", false, 46)]
        private static void DecorMenu() => Decor(false);

        /// <summary>
        /// 7 Decor (user, 2026-12-07: "add a few more x-mas deco"): strings of lights along the tops of the kit rooms'
        /// walls (mini and big bedroom, living room, playroom), a wreath, a garland and stockings in the bedrooms, two
        /// garlands with the wreath and stockings in the living room (KitLights, KitSpots); on the rooftop a candy cane on
        /// each corner block and a little tree with gifts in the north arm (RooftopSpots). Each one is a prefab instance
        /// placed in the kit or rooftop prefab, off on Halloween; the rows switch them on (they come and go with their
        /// walls). Room code doesn't count them as wall (ThemeDecor). Re-runnable: pieces the tables no longer list are
        /// taken out with their rows. DryRun: only reports.
        /// </summary>
        public static string Decor(bool dryRun)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            if (ThemeMenu.Current != ThemeState.Halloween) return Log("switch to Halloween first (Theme > Halloween).");
            var report = new StringBuilder($"{Tag} 7 Decor{(dryRun ? " (dry run)" : "")}:\n");
            if (!dryRun) PrepareImports(report);
            var prefabs = DecorPrefabs(report, !dryRun);
            if (!dryRun && prefabs.Count < DecorPieces.Length)
            {
                Debug.LogWarning(report.ToString());
                return report.ToString();
            }
            var plans = new Dictionary<string, List<DecorSpot>>();
            PlanKitDecor(report, plans);
            PlanRooftopDecor(report, plans);
            foreach (var kv in plans)
                report.AppendLine($"  {kv.Key}: {kv.Value.Count} pieces (" + string.Join(", ", kv.Value.GroupBy(s => s.piece).Select(g => $"{g.Count()} {g.Key}")) + ")");
            if (dryRun)
            {
                Debug.Log(report.ToString());
                return report.ToString();
            }

            var pack = ThemeMenu.Pack(ThemeState.Christmas);
            var want = new HashSet<string>();
            foreach (var kv in plans)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(kv.Key);
                foreach (var s in kv.Value) want.Add(Key(asset, s.parent + "/" + s.name, "GameObject", "m_IsActive"));
            }
            var old = pack.swaps.Where(r => r.note != null && r.note.StartsWith(DecorNote + ":") && !want.Contains(Key(r.asset, r.path, r.component, r.property))).ToList();
            if (old.Count > 0) report.AppendLine($"  {ThemeMenu.RemoveRows(pack, old)} old rows dropped.");
            foreach (var kv in plans)
            {
                var specs = PlaceDecor(kv.Key, kv.Value, prefabs, report);
                if (specs.Count > 0) ThemeMenu.SetRows(pack, kv.Key, specs);
            }
            EditorUtility.SetDirty(pack);
            AssetDatabase.SaveAssets();
            report.AppendLine($"  The Christmas pack has {pack.swaps.Count} rows now. Theme > Christmas puts them on.");
            Debug.Log(report.ToString());
            return report.ToString();
        }

        /// <summary>The decorations' prefabs, made or brought up to date from Xmas_Decor.fbx (Write: else only found).</summary>
        private static Dictionary<string, GameObject> DecorPrefabs(StringBuilder report, bool write)
        {
            var found = new Dictionary<string, GameObject>();
            var meshes = new Dictionary<string, Mesh>();
            foreach (var m in AssetDatabase.LoadAllAssetsAtPath(ModelsFolder + "/" + DecorFbx).OfType<Mesh>()) meshes[m.name] = m;
            var palette = write ? PaletteMaterial() : AssetDatabase.LoadAssetAtPath<Material>(PaletteMatPath);
            if (write && !AssetDatabase.IsValidFolder(DecorFolder)) AssetDatabase.CreateFolder(Folder, "Decor");
            foreach (var piece in DecorPieces)
            {
                string path = DecorFolder + "/" + piece + ".prefab";
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!meshes.TryGetValue(piece, out var mesh))
                {
                    report.AppendLine($"  missing mesh {piece} in {ModelsFolder}/{DecorFbx} (run xmas_models.py --parts decor --export Xmas_Decor)");
                    if (asset != null) found[piece] = asset;
                    continue;
                }
                bool Right(GameObject g) => g.TryGetComponent(out MeshFilter f) && f.sharedMesh == mesh && g.TryGetComponent(out MeshRenderer r)
                    && r.sharedMaterials.Length == 1 && r.sharedMaterial == palette && r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off
                    && g.GetComponent<ThemeDecor>() != null && g.GetComponent<Collider>() == null;
                if (asset != null && Right(asset))
                {
                    found[piece] = asset;
                    continue;
                }
                if (!write)
                {
                    report.AppendLine($"  {path}: would be {(asset == null ? "made" : "brought up to date")}");
                    if (asset != null) found[piece] = asset;
                    continue;
                }
                var root = asset != null ? PrefabUtility.LoadPrefabContents(path) : new GameObject(piece);
                try
                {
                    if (!root.TryGetComponent(out MeshFilter mf)) mf = root.AddComponent<MeshFilter>();
                    mf.sharedMesh = mesh;
                    if (!root.TryGetComponent(out MeshRenderer mr)) mr = root.AddComponent<MeshRenderer>();
                    mr.sharedMaterials = new[] { palette };
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    if (root.GetComponent<ThemeDecor>() == null) root.AddComponent<ThemeDecor>();
                    foreach (var c in root.GetComponents<Collider>()) Object.DestroyImmediate(c);
                    found[piece] = PrefabUtility.SaveAsPrefabAsset(root, path);
                    report.AppendLine($"  {(asset == null ? "made" : "updated")} {path}");
                }
                finally
                {
                    if (asset != null) PrefabUtility.UnloadPrefabContents(root);
                    else Object.DestroyImmediate(root);
                }
            }
            return found;
        }

        // The kit rooms' decorations, on their wall pieces (positions in the piece's own space).
        private static void PlanKitDecor(StringBuilder report, Dictionary<string, List<DecorSpot>> plans)
        {
            var spots = KitLights.SelectMany(k => k.walls.Select(w => (k.kit, k.set, wall: w, piece: (string)null, along: float.NaN, y: LightsY)))
                .Concat(KitSpots.Select(s => (s.kit, s.set, s.wall, s.piece, s.along, s.y)));
            foreach (var (kit, set, index, pieceOrNull, along, y) in spots)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(kit);
                var setRoot = asset != null ? asset.transform.Find(set) : null;
                if (setRoot == null || index >= setRoot.childCount)
                {
                    report.AppendLine($"  {Path.GetFileNameWithoutExtension(kit)}: no set {set} or no wall {index} in it, skipped");
                    continue;
                }
                var wall = setRoot.GetChild(index);
                string where = $"{set} {index} ({wall.name})";
                var mesh = wall.TryGetComponent(out MeshFilter mf) ? mf.sharedMesh : null;
                bool isWall = mesh != null && (wall.name.Contains("_Wall_") || wall.name.Contains("_Door") || wall.name.Contains("_Window"));
                if (!isWall)
                {
                    report.AppendLine($"  {where}: not a wall piece, skipped");
                    continue;
                }
                var b = mesh.bounds;
                var right = asset.transform.InverseTransformVector(wall.TransformVector(Vector3.right));
                var up = asset.transform.InverseTransformVector(wall.TransformVector(Vector3.up));
                var fwd = asset.transform.InverseTransformVector(wall.TransformVector(Vector3.forward));
                var foot = asset.transform.InverseTransformPoint(wall.position);
                // its front must face the room
                var middle = asset.transform.InverseTransformPoint(setRoot.position);
                if (Vector3.Dot(fwd, middle - foot) <= 0f)
                {
                    report.AppendLine($"  {where}: its front faces away from the room's middle, skipped");
                    continue;
                }
                float length = b.size.x * right.magnitude;
                string piece = pieceOrNull ?? (Mathf.Abs(length - 3f) < 0.05f ? "Xmas_Lights"
                    : Mathf.Abs(length - 1.5f) < 0.05f ? "Xmas_Lights_1p5"
                    : Mathf.Abs(length - 0.75f) < 0.05f ? "Xmas_Lights_0p75" : null);
                if (piece == null)
                {
                    report.AppendLine($"  {where}: {length:0.00} m long, no light string that long, skipped");
                    continue;
                }
                // the flat face of the set's plain walls (a door or window piece's frame stands out further)
                float face = setRoot.Cast<Transform>().Where(t => t.name.Contains("_Wall_") && t.TryGetComponent(out MeshFilter f) && f.sharedMesh != null)
                    .Select(t => t.GetComponent<MeshFilter>().sharedMesh.bounds.max.z).DefaultIfEmpty(b.max.z).Min();
                float lx = b.center.x;
                if (!float.IsNaN(along))
                {
                    bool alongX = Mathf.Abs(right.x) > Mathf.Abs(right.z);
                    lx = (along - (alongX ? foot.x : foot.z)) / (alongX ? right.x : right.z);
                    if (lx < b.min.x || lx > b.max.x) report.AppendLine($"  {where}: {piece} at {along} is off the piece ({b.min.x:0.00}..{b.max.x:0.00} along it)");
                }
                var scale = new Vector3(1f / right.magnitude, 1f / up.magnitude, 1f / fwd.magnitude);
                Add(plans, kit, new DecorSpot
                {
                    parent = ThemeMenu.PathOf(wall, asset.transform), name = piece, piece = piece,
                    label = $"{piece} on {set} wall {index}",
                    pos = new Vector3(lx, (y - foot.y) / up.magnitude, face + OffWall * scale.z),
                    rot = Quaternion.identity, scale = scale,
                });
            }
        }

        // The rooftop's decorations, on its root bone: their places in the bone's space where it stands once the
        // rooftop has come (its COME clip's end).
        private static void PlanRooftopDecor(StringBuilder report, Dictionary<string, List<DecorSpot>> plans)
        {
            var root = PrefabUtility.LoadPrefabContents(RooftopBase);
            try
            {
                root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                var bone = root.transform.Find(RooftopBone);
                var animator = root.GetComponentInChildren<Animator>(true);
                var come = animator != null && animator.runtimeAnimatorController != null
                    ? animator.runtimeAnimatorController.animationClips.FirstOrDefault(c => c.name.EndsWith("_COME")) : null;
                if (bone == null || come == null)
                {
                    report.AppendLine($"  {RooftopBase}: no {RooftopBone} or no COME clip, the rooftop gets none");
                    return;
                }
                come.SampleAnimation(animator.gameObject, come.length);
                string parent = ThemeMenu.PathOf(bone, root.transform);
                var ls = bone.lossyScale;
                foreach (var (name, piece, at, yaw, scale) in RooftopSpots)
                    Add(plans, RooftopBase, new DecorSpot
                    {
                        parent = parent, name = name, piece = piece, label = $"{name} on the rooftop",
                        pos = bone.InverseTransformPoint(at),
                        rot = Quaternion.Inverse(bone.rotation) * Quaternion.Euler(0f, yaw, 0f),
                        scale = new Vector3(scale / ls.x, scale / ls.y, scale / ls.z),
                    });
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }   // never saved: the sampled pose stays out
        }

        private static void Add(Dictionary<string, List<DecorSpot>> plans, string prefab, DecorSpot spot)
        {
            if (!plans.TryGetValue(prefab, out var list)) plans[prefab] = list = new List<DecorSpot>();
            list.Add(spot);
        }

        /// <summary>
        /// Puts the decorations into a prefab, off (the theme's rows switch them on): new ones as prefab instances,
        /// placed ones moved to their spots, and the ones no longer wanted (a ThemeDecor not in the list) taken out.
        /// Saves only if something changed. Returns the rows to add.
        /// </summary>
        private static List<ThemeSwap> PlaceDecor(string prefabPath, List<DecorSpot> spots, Dictionary<string, GameObject> prefabs, StringBuilder report)
        {
            var specs = new List<ThemeSwap>();
            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            int made = 0, moved = 0, removed = 0;
            try
            {
                var wanted = new HashSet<string>(spots.Select(s => s.parent + "/" + s.name));
                foreach (var d in root.GetComponentsInChildren<ThemeDecor>(true).ToList())
                {
                    if (d == null || d.transform.parent == null) continue;
                    if (wanted.Contains(ThemeMenu.PathOf(d.transform.parent, root.transform) + "/" + d.name)) continue;
                    Object.DestroyImmediate(d.gameObject);
                    removed++;
                }
                foreach (var s in spots)
                {
                    var parent = ThemeMenu.FindPart(root.transform, s.parent);
                    var prefab = prefabs[s.piece];
                    if (parent == null)
                    {
                        report.AppendLine($"  {prefabPath}: no {s.parent}, {s.label} skipped");
                        continue;
                    }
                    var have = parent.Cast<Transform>().Where(t => t.name == s.name).ToList();
                    var go = have.Count == 1 && PrefabUtility.GetCorrespondingObjectFromSource(have[0].gameObject) == prefab ? have[0].gameObject : null;
                    bool isNew = go == null;
                    if (isNew)
                    {
                        foreach (var t in have) Object.DestroyImmediate(t.gameObject);
                        go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                        go.name = s.name;
                        made++;
                    }
                    var t0 = go.transform;
                    bool off = (t0.localPosition - s.pos).sqrMagnitude > 1e-8f || Quaternion.Angle(t0.localRotation, s.rot) > 0.01f
                        || (t0.localScale - s.scale).sqrMagnitude > 1e-8f;
                    if (off || go.activeSelf)
                    {
                        if (!isNew) moved++;
                        t0.localPosition = s.pos;
                        t0.localRotation = s.rot;
                        t0.localScale = s.scale;
                        go.SetActive(false);
                    }
                    string path = s.parent + "/" + s.name;
                    if (ThemeMenu.FindPart(root.transform, path) != t0)
                    {
                        report.AppendLine($"  {prefabPath}: can't name {path}, its row skipped");
                        continue;
                    }
                    specs.Add(Spec(path, "GameObject", "m_IsActive", ThemeValueKind.Active, null, 1f, DecorNote + ": " + s.label));
                }
                if (made + moved + removed > 0)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                    report.AppendLine($"  {prefabPath}: {made} placed, {moved} moved, {removed} taken out");
                }
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            return specs;
        }

        // ---------------------------------------------------------------- shared pieces

        /// <summary>Import settings for the Christmas models (no materials, no rig) and the palette textures.</summary>
        public static void PrepareImports(StringBuilder report = null)
        {
            foreach (var g in AssetDatabase.FindAssets("t:Model", new[] { ModelsFolder }))
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                if (AssetImporter.GetAtPath(p) is not ModelImporter mi) continue;
                // Merged into the mob's, the boss's and the pine's meshes here.
                bool readable = Path.GetFileName(p) == "Snowball_Mob_Head.fbx" || Path.GetFileName(p) == BossPartsFbx || Path.GetFileName(p) == PineFbx;
                bool dirty = false;
                if (mi.materialImportMode != ModelImporterMaterialImportMode.None) { mi.materialImportMode = ModelImporterMaterialImportMode.None; dirty = true; }
                if (mi.animationType != ModelImporterAnimationType.None) { mi.animationType = ModelImporterAnimationType.None; dirty = true; }
                if (mi.importAnimation) { mi.importAnimation = false; dirty = true; }
                if (mi.importCameras) { mi.importCameras = false; dirty = true; }
                if (mi.importLights) { mi.importLights = false; dirty = true; }
                if (mi.isReadable != readable) { mi.isReadable = readable; dirty = true; }
                if (dirty)
                {
                    mi.SaveAndReimport();
                    report?.AppendLine("  import settings: " + Path.GetFileName(p));
                }
            }
            foreach (var p in new[] { PalettePng, PaletteEmissionPng })
            {
                if (AssetImporter.GetAtPath(p) is not TextureImporter ti) continue;
                bool dirty = false;
                if (ti.mipmapEnabled) { ti.mipmapEnabled = false; dirty = true; } // one colour per face: nothing to filter
                if (ti.wrapMode != TextureWrapMode.Clamp) { ti.wrapMode = TextureWrapMode.Clamp; dirty = true; }
                if (ti.filterMode != FilterMode.Bilinear) { ti.filterMode = FilterMode.Bilinear; dirty = true; }
                if (ti.textureCompression != TextureImporterCompression.Uncompressed) { ti.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
                if (ti.alphaSource != TextureImporterAlphaSource.None) { ti.alphaSource = TextureImporterAlphaSource.None; dirty = true; }
                if (!ti.sRGBTexture) { ti.sRGBTexture = true; dirty = true; }
                if (dirty)
                {
                    ti.SaveAndReimport();
                    report?.AppendLine("  import settings: " + Path.GetFileName(p));
                }
            }
        }

        /// <summary>
        /// Xmas_Palette_Mat: the atlas material's settings (URP Lit, the same faint glow) with the palette instead of the
        /// atlas, and no normal or gloss map. Everything new for Christmas wears it.
        /// </summary>
        public static Material PaletteMaterial()
        {
            var atlas = AssetDatabase.LoadAssetAtPath<Material>(AtlasMatPath);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(PaletteMatPath);
            bool create = mat == null;
            if (create)
            {
                if (!AssetDatabase.IsValidFolder(MaterialsFolder)) AssetDatabase.CreateFolder(Folder, "Materials");
                mat = new Material(atlas) { name = "Xmas_Palette_Mat" };
            }
            var baseTex = AssetDatabase.LoadAssetAtPath<Texture2D>(PalettePng);
            var emTex = AssetDatabase.LoadAssetAtPath<Texture2D>(PaletteEmissionPng);
            foreach (var name in mat.GetTexturePropertyNames())
                if (mat.HasProperty(name) && name != "_BaseMap" && name != "_MainTex" && name != "_EmissionMap") mat.SetTexture(name, null);
            mat.SetTexture("_BaseMap", baseTex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", baseTex);
            mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
            mat.SetTexture("_EmissionMap", emTex);
            mat.SetColor("_EmissionColor", Color.white);
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; // as the atlas; EmissiveIsBlack would drop _EMISSION
            foreach (var k in new[] { "_NORMALMAP", "_METALLICSPECGLOSSMAP", "_SPECGLOSSMAP", "_OCCLUSIONMAP", "_PARALLAXMAP", "_DETAIL_MULX2", "_DETAIL_SCALED" })
                mat.DisableKeyword(k);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.12f);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            if (create) AssetDatabase.CreateAsset(mat, PaletteMatPath);
            else EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);
            return mat;
        }

        /// <summary>
        /// The whack mob with a snow head: Pumpkin_Mob's skeleton without the pumpkin head (the parts that ride the head
        /// and jaw bones) plus the snowball head on the head bone and its coal mouth on the jaw, as a second part that
        /// wears the palette. Same bones, same bind pose, same name (Pumpkin_Mob). Saved as Models/Pumpkin_Mob_Snow.asset.
        /// </summary>
        public static Mesh BuildMobMesh(StringBuilder report)
        {
            var src = AssetDatabase.LoadAllAssetsAtPath(MobModel).OfType<Mesh>().FirstOrDefault(m => m.name == "Pumpkin_Mob");
            var parts = AssetDatabase.LoadAllAssetsAtPath(ModelsFolder + "/Snowball_Mob_Head.fbx").OfType<Mesh>().ToList();
            var head = parts.FirstOrDefault(m => m.name == "Snowball_Mob_Head");
            var mouth = parts.FirstOrDefault(m => m.name == "Snowball_Mob_Mouth");
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(MobModel);
            var smr = model != null ? model.GetComponentInChildren<SkinnedMeshRenderer>(true) : null;
            if (src == null || head == null || mouth == null || smr == null)
            {
                report.AppendLine("  mob: Pumpkin_Mob or Snowball_Mob_Head missing, skipped");
                return AssetDatabase.LoadAssetAtPath<Mesh>(MobSnowPath);
            }
            int headBone = Array.FindIndex(smr.bones, b => b != null && b.name == "head");
            int jawBone = Array.FindIndex(smr.bones, b => b != null && b.name == "Jaw");
            var v = src.vertices; var n = src.normals; var t = src.tangents; var uv = src.uv; var bw = src.boneWeights;
            if (headBone < 0 || jawBone < 0 || v.Length != src.vertexCount || bw.Length != v.Length || uv.Length != v.Length)
                throw new InvalidOperationException("Can't read Pumpkin_Mob's mesh or its head/Jaw bones.");
            var tris = src.GetTriangles(0);

            bool OnHead(int i)
            {
                var w = bw[i];
                int bone = w.boneIndex0; float best = w.weight0;
                if (w.weight1 > best) { best = w.weight1; bone = w.boneIndex1; }
                if (w.weight2 > best) { best = w.weight2; bone = w.boneIndex2; }
                if (w.weight3 > best) { best = w.weight3; bone = w.boneIndex3; }
                return (bone == headBone || bone == jawBone) && best > 0.5f;
            }

            // Loose parts (joined by triangles and by shared positions): a part mostly on the head/jaw bones goes.
            var parent = Enumerable.Range(0, v.Length).ToArray();
            int Root(int x) { while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; } return x; }
            void Join(int a, int b) { a = Root(a); b = Root(b); if (a != b) parent[a] = b; }
            for (int i = 0; i < tris.Length; i += 3) { Join(tris[i], tris[i + 1]); Join(tris[i], tris[i + 2]); }
            var byPos = new Dictionary<Vector3Int, int>();
            for (int i = 0; i < v.Length; i++)
            {
                var key = Vector3Int.RoundToInt(v[i] * 20000f);
                if (byPos.TryGetValue(key, out int j)) Join(i, j); else byPos[key] = i;
            }
            var total = new Dictionary<int, int>();
            var onHead = new Dictionary<int, int>();
            for (int i = 0; i < v.Length; i++)
            {
                int r = Root(i);
                total[r] = total.TryGetValue(r, out int c) ? c + 1 : 1;
                if (OnHead(i)) onHead[r] = onHead.TryGetValue(r, out int h) ? h + 1 : 1;
            }
            var drop = new HashSet<int>(total.Keys.Where(r => onHead.TryGetValue(r, out int h) && h * 2 > total[r]));
            bool byTriangle = drop.Count == 0; // one piece: drop the head's own triangles instead
            int dropVerts = drop.Sum(r => total[r]);

            var V = new List<Vector3>(); var N = new List<Vector3>(); var T = new List<Vector4>(); var U = new List<Vector2>();
            var W = new List<BoneWeight>();
            var remap = new Dictionary<int, int>();
            int Map(int i)
            {
                if (remap.TryGetValue(i, out int k)) return k;
                k = V.Count; remap[i] = k;
                V.Add(v[i]); N.Add(n[i]); T.Add(t.Length == v.Length ? t[i] : new Vector4(1, 0, 0, 1)); U.Add(uv[i]); W.Add(bw[i]);
                return k;
            }
            var body = new List<int>();
            int droppedTris = 0;
            for (int i = 0; i < tris.Length; i += 3)
            {
                bool gone = byTriangle ? OnHead(tris[i]) && OnHead(tris[i + 1]) && OnHead(tris[i + 2]) : drop.Contains(Root(tris[i]));
                if (gone) { droppedTris++; continue; }
                body.Add(Map(tris[i])); body.Add(Map(tris[i + 1])); body.Add(Map(tris[i + 2]));
            }
            var snow = new List<int>();
            void Add(Mesh m, int bone)
            {
                var pv = m.vertices; var pn = m.normals; var pt = m.tangents; var pu = m.uv; var pi = m.GetTriangles(0);
                int b = V.Count;
                for (int i = 0; i < pv.Length; i++)
                {
                    V.Add(pv[i]); N.Add(pn[i]); T.Add(pt.Length == pv.Length ? pt[i] : new Vector4(1, 0, 0, 1)); U.Add(pu[i]);
                    W.Add(new BoneWeight { boneIndex0 = bone, weight0 = 1f });
                }
                foreach (int i in pi) snow.Add(b + i);
            }
            Add(head, headBone);
            Add(mouth, jawBone);

            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MobSnowPath);
            bool create = mesh == null;
            if (create) mesh = new Mesh();
            mesh.Clear();
            mesh.name = "Pumpkin_Mob";
            mesh.indexFormat = V.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(V); mesh.SetNormals(N); mesh.SetTangents(T); mesh.SetUVs(0, U);
            mesh.boneWeights = W.ToArray();
            mesh.bindposes = src.bindposes;
            mesh.subMeshCount = 2;
            mesh.SetTriangles(body, 0);
            mesh.SetTriangles(snow, 1);
            mesh.RecalculateBounds();
            if (create) AssetDatabase.CreateAsset(mesh, MobSnowPath);
            else EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssetIfDirty(mesh);
            report.AppendLine($"  mob: {(byTriangle ? "head triangles" : $"{drop.Count} head parts ({dropVerts} verts)")} out, " +
                              $"{droppedTris} triangles gone, {snow.Count / 3} snow triangles added (bones head {headBone}, Jaw {jawBone}).");
            return mesh;
        }

        // ---------------------------------------------------------------- the snowman boss

        // How each snowman part follows the boss's bones. Bone: each loose piece rides the nearest listed bone (its rest
        // place), all of it. Otherwise the part takes the weights of the old pumpkin corners nearest to it (corners counted
        // by the bone that moves them most): each corner blends its nearest old ones (Vertex: it bends as the old pumpkin
        // did), each loose piece moves as one (Piece: a coal stays a coal) or the whole part does (Part). The head is a ball
        // round HeadTop's pivot, so the face and hat (on HeadTop, as the old face's upper half) turn over it and stay on it.
        // The parts' names are the meshes' in Snowman_Boss_Parts.fbx (xmas_models.py).
        private enum Follow { Bone, Vertex, Piece, Part }
        private static readonly string[] BossChest = { "Chest", "Spine" };
        private static readonly (string part, string[] from, Follow follow)[] BossRules =
        {
            ("Snowman_Base", new[] { "Hips" }, Follow.Bone),
            ("Snowman_Waist", new[] { "Waist" }, Follow.Vertex),
            ("Snowman_Chest", BossChest, Follow.Vertex),
            ("Snowman_Buttons", new[] { "Waist", "Chest", "Spine" }, Follow.Piece),
            ("Snowman_Shoulder.L", new[] { "UpperArm.L" }, Follow.Vertex),
            ("Snowman_Shoulder.R", new[] { "UpperArm.R" }, Follow.Vertex),
            ("Snowman_Elbow.L", new[] { "LowerArm.L" }, Follow.Vertex),
            ("Snowman_Elbow.R", new[] { "LowerArm.R" }, Follow.Vertex),
            ("Snowman_Fist.L", new[] { "Hand.L" }, Follow.Vertex),
            ("Snowman_Fist.R", new[] { "Hand.R" }, Follow.Vertex),
            ("Snowman_Head", new[] { "Head" }, Follow.Bone),
            ("Snowman_Eyes", new[] { "eye.L", "eye.R" }, Follow.Bone),
            ("Snowman_Brows", new[] { "HeadTop" }, Follow.Bone),
            ("Snowman_Nose", new[] { "HeadTop" }, Follow.Bone),
            ("Snowman_Mouth", new[] { "HeadTop" }, Follow.Bone),
            ("Snowman_Hat", new[] { "HeadTop" }, Follow.Bone),
            ("Snowman_Scarf", BossChest, Follow.Part),
        };
        private const string BossButtPart = "Snowman_Base"; // the slide butt: its own submesh (1), as Pumpkin Boss Butt Split makes it
        private const int BossPumpkinVerts = 200;           // a loose part of the old mesh this big is a pumpkin; smaller ones are vines
        // Vines on these bones go (they wrapped the body's pumpkins: brown streaks on snow); the arms' and fists' stay as
        // stick arms and twig fingers.
        private static readonly string[] BossBodyVines = { "Hips", "Waist", "Spine", "Chest" };
        private const int BarkSwatch = 7;                   // Xmas palette: the twigs' brown
        private const int PaletteSwatches = 32;

        // The boss's cracks in snow: dark blue-grey cores, an icy lip, a cold tint near the break (not pumpkin flesh).
        private static readonly (string prop, Color color)[] SnowCracks =
        {
            ("_CoreColor", new Color(0.02f, 0.03f, 0.06f, 1f)),
            ("_CoreEdgeColor", new Color(0.10f, 0.16f, 0.26f, 1f)),
            ("_LipColor", new Color(0.80f, 0.90f, 1.00f, 1f)),
            ("_WarmColor", new Color(0.10f, 0.25f, 0.45f, 1f)),
        };

        /// <summary>
        /// Snowman_Boss_Z (user, 2026-12-07: "use the Pumpkin Man, change the pumpkin to snow ball ... use Pumpkin_Boss_Z's
        /// moves"): Pumpkin_Boss_Z's mesh with every pumpkin swapped for the snowman parts of Snowman_Boss_Parts.fbx, on the
        /// same bones and bind pose, so all its moves play as they are. The vines stay (brown twigs). Each part follows the
        /// bones as the old pumpkin under it did (BossRules); the bottom ball is the slide butt's part (submesh 1: the crack
        /// overlay and the butt collider), and every corner keeps its rest position in UV3 (the crack overlay reads it).
        /// Saved as Models/Snowman_Boss_Z.asset, named as the old mesh.
        /// </summary>
        public static Mesh BuildBossMesh(StringBuilder report)
        {
            var src = AssetDatabase.LoadAllAssetsAtPath(BossModel).OfType<Mesh>().FirstOrDefault(m => m.name == BossMeshName);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(BossModel);
            var smr = model != null && src != null ? model.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(s => s.sharedMesh == src) : null;
            var parts = new Dictionary<string, Mesh>();
            foreach (var m in AssetDatabase.LoadAllAssetsAtPath(ModelsFolder + "/" + BossPartsFbx).OfType<Mesh>()) parts[m.name] = m;
            if (smr == null || parts.Count == 0)
            {
                report.AppendLine("  boss: Pumpkin_Boss_Z or " + BossPartsFbx + " missing, skipped");
                return AssetDatabase.LoadAssetAtPath<Mesh>(BossSnowPath);
            }
            var boneNames = smr.bones.Select(b => b != null ? b.name : "").ToArray();
            var v = src.vertices; var n = src.normals; var t = src.tangents; var bw = src.boneWeights;
            if (v.Length == 0 || bw.Length != v.Length || n.Length != v.Length)
                throw new InvalidOperationException("Can't read Pumpkin_Boss_Z's mesh (corners, normals or bone weights).");

            // The old mesh's loose parts (joined by triangles and by shared positions): big ones are pumpkins, small ones vines.
            var parent = Enumerable.Range(0, v.Length).ToArray();
            int Root(int x) { while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; } return x; }
            void Join(int a, int b) { a = Root(a); b = Root(b); if (a != b) parent[a] = b; }
            var subTris = new int[src.subMeshCount][];
            for (int s = 0; s < src.subMeshCount; s++)
            {
                subTris[s] = src.GetTriangles(s);
                for (int i = 0; i < subTris[s].Length; i += 3) { Join(subTris[s][i], subTris[s][i + 1]); Join(subTris[s][i], subTris[s][i + 2]); }
            }
            var byPos = new Dictionary<Vector3Int, int>();
            for (int i = 0; i < v.Length; i++)
            {
                var key = Vector3Int.RoundToInt(v[i] * 20000f);
                if (byPos.TryGetValue(key, out int j)) Join(i, j); else byPos[key] = i;
            }
            var size = new Dictionary<int, int>();
            for (int i = 0; i < v.Length; i++) { int r = Root(i); size[r] = size.TryGetValue(r, out int c) ? c + 1 : 1; }
            bool Pumpkin(int i) => size[Root(i)] >= BossPumpkinVerts;
            string Main(BoneWeight w)
            {
                int bone = w.boneIndex0; float best = w.weight0;
                if (w.weight1 > best) { best = w.weight1; bone = w.boneIndex1; }
                if (w.weight2 > best) { best = w.weight2; bone = w.boneIndex2; }
                if (w.weight3 > best) { bone = w.boneIndex3; }
                return bone >= 0 && bone < boneNames.Length ? boneNames[bone] : "";
            }
            // The pumpkins' corners by the bone that moves them most: where the snowman parts take their weights from.
            var byBone = new Dictionary<string, List<int>>();
            for (int i = 0; i < v.Length; i++)
            {
                if (!Pumpkin(i)) continue;
                string b = Main(bw[i]);
                if (!byBone.TryGetValue(b, out var list)) byBone[b] = list = new List<int>();
                list.Add(i);
            }
            // Each vine by the bone that moves most of it: the body's go.
            var vineVotes = new Dictionary<int, Dictionary<string, int>>();
            for (int i = 0; i < v.Length; i++)
            {
                if (Pumpkin(i)) continue;
                int r = Root(i);
                if (!vineVotes.TryGetValue(r, out var votes)) vineVotes[r] = votes = new Dictionary<string, int>();
                string b = Main(bw[i]);
                votes[b] = votes.TryGetValue(b, out int c) ? c + 1 : 1;
            }
            var bodyVine = new HashSet<int>(vineVotes.Where(kv => BossBodyVines.Contains(kv.Value.OrderByDescending(x => x.Value).First().Key)).Select(kv => kv.Key));
            bool Kept(int i) => !Pumpkin(i) && !bodyVine.Contains(Root(i));
            // Where each bone sits in the bind pose (mesh space).
            var bindposes = src.bindposes;
            var restAt = bindposes.Select(m => m.inverse.MultiplyPoint3x4(Vector3.zero)).ToArray();

            var V = new List<Vector3>(); var N = new List<Vector3>(); var T = new List<Vector4>(); var U = new List<Vector2>();
            var W = new List<BoneWeight>();
            var sub0 = new List<int>(); var sub1 = new List<int>();

            // The vines, as they were, painted the palette's bark brown (darker low down, as the palette's swatches go).
            var vineLo = new Dictionary<int, float>(); var vineHi = new Dictionary<int, float>();
            for (int i = 0; i < v.Length; i++)
            {
                if (Pumpkin(i)) continue;
                int r = Root(i);
                vineLo[r] = vineLo.TryGetValue(r, out float lo) ? Mathf.Min(lo, v[i].y) : v[i].y;
                vineHi[r] = vineHi.TryGetValue(r, out float hi) ? Mathf.Max(hi, v[i].y) : v[i].y;
            }
            var remap = new Dictionary<int, int>();
            int Map(int i)
            {
                if (remap.TryGetValue(i, out int k)) return k;
                k = V.Count; remap[i] = k;
                int r = Root(i);
                float share = Mathf.InverseLerp(vineLo[r], vineHi[r], v[i].y);
                V.Add(v[i]); N.Add(n[i]); T.Add(t.Length == v.Length ? t[i] : new Vector4(1, 0, 0, 1));
                U.Add(new Vector2((BarkSwatch + 0.5f) / PaletteSwatches, 0.06f + 0.88f * share));
                W.Add(bw[i]);
                return k;
            }
            int vineTris = 0;
            for (int s = 0; s < subTris.Length; s++)
            {
                var into = s == 1 ? sub1 : sub0;
                for (int i = 0; i < subTris[s].Length; i += 3)
                {
                    int a = subTris[s][i], b = subTris[s][i + 1], c = subTris[s][i + 2];
                    if (!Kept(a) || !Kept(b) || !Kept(c)) continue;
                    into.Add(Map(a)); into.Add(Map(b)); into.Add(Map(c));
                    vineTris++;
                }
            }
            int vineVerts = V.Count;

            // The snowman parts, each on the bones of the old pumpkin corners nearest to it.
            const int K = 6;
            var missing = new List<string>();
            var summary = new List<string>();
            foreach (var (name, from, follow) in BossRules)
            {
                if (!parts.TryGetValue(name, out var part)) { missing.Add(name); continue; }
                var pv = part.vertices; var pn = part.normals; var pt = part.tangents; var pu = part.uv; var ptri = part.GetTriangles(0);
                var ride = from.Select(b => Array.IndexOf(boneNames, b)).Where(b => b >= 0).ToArray();
                var pool = follow == Follow.Bone ? Array.Empty<int>() : from.Where(byBone.ContainsKey).SelectMany(b => byBone[b]).ToArray();
                if (follow == Follow.Bone ? ride.Length == 0 : pool.Length == 0)
                {
                    missing.Add(name + " (no " + (follow == Follow.Bone ? "bone " : "old corners on ") + string.Join("/", from) + ")");
                    continue;
                }
                // Each corner's blend of its K nearest old corners (closer counts more), and how near it is.
                var blend = new Dictionary<int, float>[pv.Length];
                var near = new float[pv.Length];
                var bestD = new float[K]; var bestI = new int[K];
                for (int i = 0; i < pv.Length && follow != Follow.Bone; i++)
                {
                    for (int k = 0; k < K; k++) { bestD[k] = float.MaxValue; bestI[k] = -1; }
                    foreach (int j in pool)
                    {
                        float d = (v[j] - pv[i]).sqrMagnitude;
                        if (d >= bestD[K - 1]) continue;
                        int at = K - 1;
                        while (at > 0 && bestD[at - 1] > d) { bestD[at] = bestD[at - 1]; bestI[at] = bestI[at - 1]; at--; }
                        bestD[at] = d; bestI[at] = j;
                    }
                    var acc = new Dictionary<int, float>();
                    for (int k = 0; k < K && bestI[k] >= 0; k++)
                        AddWeights(acc, bw[bestI[k]], 1f / (bestD[k] + 1e-5f));
                    blend[i] = acc;
                    near[i] = Mathf.Sqrt(bestD[0]);
                }
                // Pieces (or the whole part) move as one: the blend of its corners, the ones nearest the old pumpkin most;
                // on a bone, the nearest listed one.
                int[] group = new int[pv.Length];
                if (follow == Follow.Piece || follow == Follow.Bone)
                {
                    var pp = Enumerable.Range(0, pv.Length).ToArray();
                    int PRoot(int x) { while (pp[x] != x) { pp[x] = pp[pp[x]]; x = pp[x]; } return x; }
                    for (int i = 0; i < ptri.Length; i += 3)
                    {
                        int a = PRoot(ptri[i]), b = PRoot(ptri[i + 1]), c = PRoot(ptri[i + 2]);
                        if (a != b) pp[a] = b;
                        c = PRoot(c); b = PRoot(b);
                        if (c != b) pp[c] = b;
                    }
                    var pos = new Dictionary<Vector3Int, int>();
                    for (int i = 0; i < pv.Length; i++)
                    {
                        var key = Vector3Int.RoundToInt(pv[i] * 20000f);
                        if (pos.TryGetValue(key, out int j)) { int a = PRoot(i), b = PRoot(j); if (a != b) pp[a] = b; }
                        else pos[key] = i;
                    }
                    for (int i = 0; i < pv.Length; i++) group[i] = PRoot(i);
                }
                var weights = new BoneWeight[pv.Length];
                if (follow == Follow.Vertex)
                {
                    for (int i = 0; i < pv.Length; i++) weights[i] = TopFour(blend[i]);
                }
                else if (follow == Follow.Bone)
                {
                    var middle = new Dictionary<int, Vector3>(); var count = new Dictionary<int, int>();
                    for (int i = 0; i < pv.Length; i++)
                    {
                        middle[group[i]] = (middle.TryGetValue(group[i], out var m) ? m : Vector3.zero) + pv[i];
                        count[group[i]] = count.TryGetValue(group[i], out int c) ? c + 1 : 1;
                    }
                    var bone = middle.ToDictionary(kv => kv.Key, kv =>
                    {
                        var at = kv.Value / count[kv.Key];
                        return ride.OrderBy(b => (restAt[b] - at).sqrMagnitude).First();
                    });
                    for (int i = 0; i < pv.Length; i++) weights[i] = new BoneWeight { boneIndex0 = bone[group[i]], weight0 = 1f };
                }
                else
                {
                    var sums = new Dictionary<int, Dictionary<int, float>>();
                    for (int i = 0; i < pv.Length; i++)
                    {
                        if (!sums.TryGetValue(group[i], out var acc)) sums[group[i]] = acc = new Dictionary<int, float>();
                        float total = blend[i].Values.Sum();
                        float pull = 1f / (near[i] * near[i] + 1e-4f);
                        foreach (var kv in blend[i]) acc[kv.Key] = (acc.TryGetValue(kv.Key, out float x) ? x : 0f) + kv.Value / total * pull;
                    }
                    var done = sums.ToDictionary(kv => kv.Key, kv => TopFour(kv.Value));
                    for (int i = 0; i < pv.Length; i++) weights[i] = done[group[i]];
                }
                int start = V.Count;
                for (int i = 0; i < pv.Length; i++)
                {
                    V.Add(pv[i]); N.Add(pn.Length == pv.Length ? pn[i] : Vector3.up);
                    T.Add(pt.Length == pv.Length ? pt[i] : new Vector4(1, 0, 0, 1));
                    U.Add(pu.Length == pv.Length ? pu[i] : Vector2.zero);
                    W.Add(weights[i]);
                }
                var into = name == BossButtPart ? sub1 : sub0;
                foreach (int i in ptri) into.Add(start + i);
                // The report: the part's main bones.
                var share = new Dictionary<int, float>();
                foreach (var w in weights) AddWeights(share, w, 1f);
                float all = share.Values.Sum();
                summary.Add(name.Replace("Snowman_", "") + " " + string.Join("/", share.OrderByDescending(kv => kv.Value).Take(3)
                    .Select(kv => boneNames[kv.Key] + " " + Mathf.RoundToInt(kv.Value / all * 100f) + "%")));
            }
            if (missing.Count > 0) report.AppendLine("  boss: missing parts " + string.Join(", ", missing));

            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(BossSnowPath);
            bool create = mesh == null;
            if (create) mesh = new Mesh();
            mesh.Clear();
            mesh.name = BossMeshName;
            mesh.indexFormat = V.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(V); mesh.SetNormals(N); mesh.SetTangents(T); mesh.SetUVs(0, U);
            mesh.SetUVs(3, V); // rest positions: the crack overlay's cylinder
            mesh.boneWeights = W.ToArray();
            mesh.bindposes = src.bindposes;
            mesh.subMeshCount = 2;
            mesh.SetTriangles(sub0, 0);
            mesh.SetTriangles(sub1, 1);
            mesh.RecalculateBounds();
            if (create) AssetDatabase.CreateAsset(mesh, BossSnowPath);
            else EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssetIfDirty(mesh);
            report.AppendLine($"  boss: {vineVerts} vine corners kept as twigs ({vineTris} triangles; {bodyVine.Count} vines off the body balls), " +
                              $"{V.Count - vineVerts} snowman corners on the old bones:");
            report.AppendLine("    " + string.Join("; ", summary));
            return mesh;
        }

        // Palette swatches (Exports/Xmas/tools/xmas_models.py SW; dark at the bottom of a swatch, light at the top).
        private const int SnowSwatch = 0, CoalSwatch = 2, PineSwatch = 5, RedSwatch = 8, CandleSwatch = 26;
        private static readonly Color CandleDark = new(0.85f, 0.80f, 0.70f), CandleLight = new(1.00f, 0.98f, 0.92f);

        /// <summary>
        /// The rooftop's giant (Pumpkin_Boss.prefab, the pumpkin-headed skeleton that climbs out of a barrel at the end):
        /// its own mesh with every atlas corner moved onto the palette: the pumpkin head in snow (its shading kept), the
        /// face holes in coal, the tongue red, the stem pine, and the skeleton bone-white (CANDLE, nearest its colour).
        /// Same bones, same shape, same name. A face whose corners land on two swatches would show the swatches between
        /// them, so it takes the colour under its middle and gets its own corner copies. Its atlas slot gets the palette;
        /// the barrel's slots stay. Saved as Models/Pumpkin_Giant_Snow.asset.
        /// </summary>
        public static Mesh BuildGiantMesh(StringBuilder report)
        {
            var src = AssetDatabase.LoadAllAssetsAtPath(GiantModel).OfType<Mesh>().FirstOrDefault(m => m.name == GiantMeshName);
            var atlas = AssetDatabase.LoadAssetAtPath<Material>(AtlasMatPath);
            var tex = atlas != null ? atlas.GetTexture("_BaseMap") : null;
            if (src == null || tex == null)
            {
                report.AppendLine("  giant: the Pumpkin_Boss mesh or the atlas is missing, skipped");
                return AssetDatabase.LoadAssetAtPath<Mesh>(GiantSnowPath);
            }
            if (src.blendShapeCount > 0)
            {
                report.AppendLine("  giant: its mesh has blend shapes now (not handled), skipped");
                return AssetDatabase.LoadAssetAtPath<Mesh>(GiantSnowPath);
            }
            // The atlas isn't readable: read it back from the GPU (sRGB values, as in the PNG).
            var rt = RenderTexture.GetTemporary(tex.width, tex.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(tex, rt);
            var was = RenderTexture.active;
            RenderTexture.active = rt;
            var px = new Texture2D(tex.width, tex.height, TextureFormat.RGBA32, false);
            px.ReadPixels(new Rect(0, 0, tex.width, tex.height), 0, 0);
            px.Apply();
            RenderTexture.active = was;
            RenderTexture.ReleaseTemporary(rt);

            var copy = Object.Instantiate(src);
            var oldUv = copy.uv;
            var tris = copy.GetTriangles(0);
            var others = new HashSet<int>();
            for (int s = 1; s < copy.subMeshCount; s++) others.UnionWith(copy.GetTriangles(s));
            var colour = new Dictionary<int, Color>();
            var swatchOf = new Dictionary<int, int>();
            int shared = 0;
            foreach (int i in tris)
            {
                if (colour.ContainsKey(i)) continue;
                if (others.Contains(i)) { shared++; colour[i] = Color.clear; continue; } // a barrel corner too: leave it
                colour[i] = px.GetPixelBilinear(oldUv[i].x, oldUv[i].y);
                swatchOf[i] = GiantSwatch(colour[i]);
            }

            // Faces across two swatches: the swatch under the face's middle, on copies of the corners that differ.
            var verts = new List<Vector3>(); copy.GetVertices(verts);
            var normals = new List<Vector3>(); copy.GetNormals(normals);
            var tangents = new List<Vector4>(); copy.GetTangents(tangents);
            var colors = new List<Color>(); copy.GetColors(colors);
            var uvs = new List<Vector4>[8];
            for (int ch = 0; ch < 8; ch++)
                if (copy.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0 + ch)) { uvs[ch] = new List<Vector4>(); copy.GetUVs(ch, uvs[ch]); }
            var perVertex = copy.GetBonesPerVertex().ToArray();
            var weights = copy.GetAllBoneWeights().ToArray();
            var firstWeight = new int[perVertex.Length];
            for (int i = 1; i < perVertex.Length; i++) firstWeight[i] = firstWeight[i - 1] + perVertex[i - 1];
            var newPerVertex = new List<byte>(perVertex);
            var newWeights = new List<BoneWeight1>(weights);
            var copies = new Dictionary<(int vertex, int swatch), int>();
            var copyOf = new Dictionary<int, (int vertex, int swatch)>();
            int Corner(int v, int swatch)
            {
                if (swatchOf[v] == swatch) return v;
                if (copies.TryGetValue((v, swatch), out int c)) return c;
                c = verts.Count;
                verts.Add(verts[v]);
                if (normals.Count > v) normals.Add(normals[v]);
                if (tangents.Count > v) tangents.Add(tangents[v]);
                if (colors.Count > v) colors.Add(colors[v]);
                foreach (var list in uvs) list?.Add(list[v]);
                newPerVertex.Add(perVertex[v]);
                for (int k = 0; k < perVertex[v]; k++) newWeights.Add(weights[firstWeight[v] + k]);
                copies[(v, swatch)] = c;
                copyOf[c] = (v, swatch);
                return c;
            }
            int mixed = 0;
            for (int f = 0; f < tris.Length; f += 3)
            {
                int a = tris[f], b = tris[f + 1], c = tris[f + 2];
                if (!swatchOf.ContainsKey(a) || !swatchOf.ContainsKey(b) || !swatchOf.ContainsKey(c)) continue;
                if (swatchOf[a] == swatchOf[b] && swatchOf[b] == swatchOf[c]) continue;
                var mid = (oldUv[a] + oldUv[b] + oldUv[c]) / 3f;
                int s = GiantSwatch(px.GetPixelBilinear(mid.x, mid.y));
                tris[f] = Corner(a, s); tris[f + 1] = Corner(b, s); tris[f + 2] = Corner(c, s);
                mixed++;
            }
            Object.DestroyImmediate(px);

            // The new UVs: the swatch's column, the height from the old colour.
            var counts = new Dictionary<string, int>();
            for (int i = 0; i < verts.Count; i++)
            {
                int v = i, s;
                if (copyOf.TryGetValue(i, out var from)) { v = from.vertex; s = from.swatch; }
                else if (!swatchOf.TryGetValue(i, out s)) continue; // not on the atlas slot
                float t = GiantHeight(colour[v], s);
                uvs[0][i] = new Vector4((s + 0.5f) / PaletteSwatches, 0.06f + 0.88f * Mathf.Clamp01(t), 0f, 0f);
                string what = s switch { SnowSwatch => "snow", CoalSwatch => "coal", PineSwatch => "pine", RedSwatch => "tongue", _ => "bone" };
                counts[what] = (counts.TryGetValue(what, out int n) ? n : 0) + 1;
            }
            copy.SetVertices(verts);
            if (normals.Count == verts.Count) copy.SetNormals(normals);
            if (tangents.Count == verts.Count) copy.SetTangents(tangents);
            if (colors.Count == verts.Count) copy.SetColors(colors);
            for (int ch = 0; ch < 8; ch++) if (uvs[ch] != null) copy.SetUVs(ch, uvs[ch]);
            using (var bpv = new Unity.Collections.NativeArray<byte>(newPerVertex.ToArray(), Unity.Collections.Allocator.Temp))
            using (var bw = new Unity.Collections.NativeArray<BoneWeight1>(newWeights.ToArray(), Unity.Collections.Allocator.Temp))
                copy.SetBoneWeights(bpv, bw);
            copy.SetTriangles(tris, 0);
            copy.RecalculateBounds();
            copy.name = GiantMeshName;

            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(GiantSnowPath);
            if (mesh == null) AssetDatabase.CreateAsset(mesh = copy, GiantSnowPath);
            else
            {
                EditorUtility.CopySerialized(copy, mesh); // keeps the asset (and the rows pointing at it)
                Object.DestroyImmediate(copy);
            }
            mesh.name = GiantMeshName; // CreateAsset names it after the file
            EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssetIfDirty(mesh);
            report.AppendLine("  giant: " + string.Join(", ", counts.OrderByDescending(kv => kv.Value).Select(kv => kv.Value + " " + kv.Key)) +
                              $" corners on the palette ({copies.Count} corner copies for {mixed} faces across two colours" +
                              (shared > 0 ? $", {shared} barrel corners left" : "") + ")");
            return mesh;
        }

        // The giant's atlas colours: dark = the face holes, red = the tongue, pale = the bones, green = the stem, the
        // rest (orange) = the pumpkin.
        private static int GiantSwatch(Color c)
        {
            Color.RGBToHSV(c, out float h, out float sat, out _);
            float hue = h * 360f, lum = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
            if (lum < 0.22f) return CoalSwatch;
            if ((hue < 12f || hue >= 340f) && sat > 0.5f) return RedSwatch;
            if (sat < 0.30f && lum > 0.55f) return CandleSwatch;
            if (hue >= 50f && hue < 170f) return PineSwatch;
            return SnowSwatch;
        }

        // Where in its swatch a colour sits (0 = the swatch's dark end, 1 = its light end).
        private static float GiantHeight(Color c, int swatch)
        {
            float lum = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
            switch (swatch)
            {
                case CoalSwatch: return Mathf.Lerp(0.1f, 0.9f, Mathf.Clamp01(lum / 0.22f));
                case RedSwatch: return 0.4f;
                case PineSwatch: return Mathf.InverseLerp(0.20f, 0.45f, lum);
                case CandleSwatch:
                {
                    // The nearest point of the bone swatch's gradient (the skeleton keeps its look).
                    Vector3 d = new(CandleDark.r, CandleDark.g, CandleDark.b), l = new(CandleLight.r, CandleLight.g, CandleLight.b), x = new(c.r, c.g, c.b);
                    return Mathf.Clamp01(Vector3.Dot(x - d, l - d) / (l - d).sqrMagnitude);
                }
                default: return Mathf.Lerp(0.25f, 1f, Mathf.InverseLerp(0.35f, 0.80f, lum)); // snow keeps the pumpkin's shading
            }
        }

        private static void AddWeights(Dictionary<int, float> acc, BoneWeight w, float scale)
        {
            void One(int bone, float weight)
            {
                if (weight <= 0f) return;
                acc[bone] = (acc.TryGetValue(bone, out float x) ? x : 0f) + weight * scale;
            }
            One(w.boneIndex0, w.weight0); One(w.boneIndex1, w.weight1); One(w.boneIndex2, w.weight2); One(w.boneIndex3, w.weight3);
        }

        // The four biggest, adding up to 1 (Unity skins with at most four bones a corner here).
        private static BoneWeight TopFour(Dictionary<int, float> acc)
        {
            var top = acc.Where(kv => kv.Value > 0f).OrderByDescending(kv => kv.Value).Take(4).ToArray();
            float sum = top.Sum(kv => kv.Value);
            var w = new BoneWeight();
            if (top.Length == 0 || sum <= 0f) return w;
            w.boneIndex0 = top[0].Key; w.weight0 = top[0].Value / sum;
            if (top.Length > 1) { w.boneIndex1 = top[1].Key; w.weight1 = top[1].Value / sum; }
            if (top.Length > 2) { w.boneIndex2 = top[2].Key; w.weight2 = top[2].Value / sum; }
            if (top.Length > 3) { w.boneIndex3 = top[3].Key; w.weight3 = top[3].Value / sum; }
            return w;
        }

        private static string Log(string why)
        {
            Debug.LogError($"{Tag} {why}");
            return "FAILED: " + why;
        }
    }
}
