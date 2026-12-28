using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Game.Story;
using Game.Themes;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Theme > Christmas Setup > 44 Snow Fruit Tree (user, 2026-12-25: "Model the new Snow Fruit Tree
    /// using the original Pumpkin Tree's rig, growth animation, dimensions and 16 fruit attachment points"; the brief is
    /// plan/art/Pumpkin-Tree/Snow-Fruit/README.md): at Christmas the rooftop's tree is a chestnut tree with a snowy crown.
    /// - Only the look changes: a mesh on the old tree's own bones (Pumpkin_Tree.prefab's skinned mesh), so its growth clip,
    ///   fruit spots, colliders, health, light, mist and events stay. Its leaves are 170 separate clumps like the old
    ///   ones, so SeedTreeLeaves thins and fills it by the seed pieces as before.
    /// - Pumpkin_Tree_Drop's 18 pieces are the new tree cut where the old one broke, each on its old piece's place.
    /// - The big snowball grows with it (Shell Grows, 2026-12-26) and cracks after 11 seconds, as it always did; a smaller one inside it (Snow_Core, only
    ///   a look: nothing touches it) stays in the fork, as the concept shows. The fruit keeps its own rows.
    /// - A stem and eight leaves hold it, and open as it cracks (Greenheart, 2026-12-27; its own switch is menu 45).
    /// Models from Tools/Art/Snow_Fruit_Tree (model.py, break.py). Works with Christmas on or off; safe to run again.
    /// "44 ... Off" gives Christmas the old tree back. Halloween is unchanged.
    /// </summary>
    public static class ThemeSnowFruitTreeMenu
    {
        private const string Tag = "[Snow Fruit Tree]";
        private const string MenuPath = "Tools/429 Game/Theme/Christmas Setup/44 Snow Fruit Tree";
        private const string Note = "Snow Fruit Tree";
        private const string TreePrefab = "Assets/Prefabs/Items/Breakable/Pumpkin_Tree.prefab";
        private const string Folder = ChristmasThemeSetup.ModelsFolder + "/Snow_Fruit_Tree";
        private const string TreeFbx = Folder + "/Snow_Fruit_Tree.fbx";
        private const string DropFbx = Folder + "/Snow_Fruit_Tree_Drop.fbx";
        private const string CoreFbx = Folder + "/Snow_Fruit_Core.fbx";
        private const string MeshPath = Folder + "/Snow_Fruit_Tree.asset";
        private const string Colours = "Assets/Themes/Christmas/Textures/Rooftop/Snow_Fruit_Tree_Colours.png";
        private const string Glow = "Assets/Themes/Christmas/Textures/Rooftop/Snow_Fruit_Tree_Glow.png";
        private const string WoodMat = ChristmasThemeSetup.MaterialsFolder + "/Snow_Fruit_Tree_Mat.mat";
        // (SeedTreeLeaves finds the leaves by "Lea" in their material's name.)
        private const string LeavesMat = ChristmasThemeSetup.MaterialsFolder + "/Snow_Fruit_Leaves_Mat.mat";

        [MenuItem(MenuPath, false, 84)]
        private static void OnMenu() => Debug.Log(Run());
        [MenuItem(MenuPath + " Off", false, 84)]
        private static void OffMenu() => Debug.Log(Off());

        public static string Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return $"{Tag} Stop play mode first.";
            var report = new StringBuilder(Tag + "\n");
            var pack = ThemeMenu.Pack(ThemeState.Christmas);
            var wood = Paint(WoodMat, false, 1.5f);
            var leaves = Paint(LeavesMat, true, 1.5f);

            // The tree: the new mesh, its corners tied to the bones as the prefab lists them.
            Import(TreeFbx, true);
            var made = AssetDatabase.LoadAssetAtPath<GameObject>(TreeFbx).GetComponentInChildren<SkinnedMeshRenderer>(true);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TreePrefab);
            var worn = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(s => s.sharedMesh != null && s.sharedMesh.subMeshCount == 2);
            if (made.sharedMesh.subMeshCount != 2) return $"{Tag} {TreeFbx}: {made.sharedMesh.subMeshCount} material slots, 2 wanted (wood, leaves).";
            var mesh = ThemeNewSnowBugsMenu.Fit(made, worn, MeshPath, report, true); // (SeedTreeLeaves reads it)
            var clumps = SeedTreeLeaves.Leaves.Of(mesh, 1, true);
            report.AppendLine($"  leaf clumps: {(clumps != null ? clumps.Count : 0)} (the old tree has 170); readable {mesh.isReadable}");
            string core = Core(report, wood);
            string part = ThemeMenu.PathOf(worn.transform, prefab.transform);
            ThemeMenu.SetRows(pack, TreePrefab, new List<ThemeSwap>
            {
                Row(part, "SkinnedMeshRenderer", "m_Mesh", mesh), Row(part, "Renderer", "m_Materials.Array.data[0]", wood),
                Row(part, "Renderer", "m_Materials.Array.data[1]", leaves),
                new() { path = core, component = "GameObject", property = "m_IsActive", kind = ThemeValueKind.Active, themeFloat = 1f, note = Note },
            });

            // Its pieces. One two-sided material for wood and leaves alike: they share the picture.
            Import(DropFbx, false);
            var pieces = AssetDatabase.LoadAllAssetsAtPath(DropFbx).OfType<Mesh>().ToDictionary(m => m.name);
            var drop = AssetDatabase.LoadAssetAtPath<GameObject>(ThemeTreePiecesSnowMenu.DropPrefab);
            var specs = new List<ThemeSwap>();
            int fitted = 0;
            foreach (var f in drop.GetComponentsInChildren<MeshFilter>(true))
            {
                int dot = f.name.LastIndexOf('.');
                if (!f.name.StartsWith("Pumpkin_Tree_Drop") || dot < 0 || !pieces.TryGetValue("Snow_Tree_Piece_" + f.name.Substring(dot + 1), out var piece)) continue;
                string at = ThemeMenu.PathOf(f.transform, drop.transform);
                specs.Add(Row(at, "MeshFilter", "m_Mesh", piece));
                int slots = f.TryGetComponent(out MeshRenderer r) ? r.sharedMaterials.Length : 0;
                for (int i = 0; i < slots; i++) specs.Add(Row(at, "Renderer", $"m_Materials.Array.data[{i}]", leaves));
                if (slots < piece.subMeshCount) report.AppendLine($"  {f.name}: {slots} material slots, its new mesh has {piece.subMeshCount} parts!");
                fitted++;
            }
            ThemeMenu.SetRows(pack, ThemeTreePiecesSnowMenu.DropPrefab, specs);
            EditorUtility.SetDirty(pack);
            AssetDatabase.SaveAssets();
            report.AppendLine($"  {fitted} broken pieces, {specs.Count} rows; theme now {ThemeMenu.Current}; the pack has {pack.swaps.Count} rows.");
            return report.ToString();
        }

        /// <summary>Christmas wears the old tree again (its pieces the old snowy bark). The files stay.</summary>
        public static string Off()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return $"{Tag} Stop play mode first.";
            var pack = ThemeMenu.Pack(ThemeState.Christmas);
            var drop = AssetDatabase.LoadAssetAtPath<GameObject>(ThemeTreePiecesSnowMenu.DropPrefab);
            var bark = AssetDatabase.LoadAssetAtPath<Material>(ThemeTreePiecesSnowMenu.SnowMatPath);
            var mine = pack.swaps.Where(r => r.note == Note).ToList();
            var first = mine.Where(r => r.asset == drop && r.property == "m_Materials.Array.data[0]").Select(r => r.path).ToList();
            int rows = ThemeMenu.RemoveRows(pack, mine);
            if (bark != null)
                ThemeMenu.SetRows(pack, ThemeTreePiecesSnowMenu.DropPrefab, first.Select(p =>
                    new ThemeSwap { path = p, component = "Renderer", property = "m_Materials.Array.data[0]", kind = ThemeValueKind.Object, themeObject = bark, note = ThemeTreePiecesSnowMenu.Note }).ToList());
            AssetDatabase.SaveAssets();
            return $"{Tag} off: {rows} rows taken out, {first.Count} pieces wear the old snowy bark.";
        }

        // The pale ball that stays in the fork: beside the one that cracks, small enough to be hidden in it while it shakes.
        // Off in the prefab (Halloween); its row turns it on. Returns its path.
        private static string Core(StringBuilder report, Material look_)
        {
            Import(CoreFbx, false);
            var pale = AssetDatabase.LoadAllAssetsAtPath(CoreFbx).OfType<Mesh>().First();
            var root = PrefabUtility.LoadPrefabContents(TreePrefab);
            try
            {
                var shell = root.GetComponentsInChildren<MeshFilter>(true).First(f => f.name == "Stone_Pumpkin").transform;
                var ball = shell.parent.Find("Snow_Core");
                if (ball == null) ball = new GameObject("Snow_Core", typeof(MeshFilter), typeof(MeshRenderer)).transform;
                ball.SetParent(shell.parent, false);
                ball.gameObject.layer = shell.gameObject.layer;
                var pack = ThemeMenu.Pack(ThemeState.Christmas);
                string at = ThemeMenu.PathOf(shell, root.transform);
                var tree = AssetDatabase.LoadAssetAtPath<GameObject>(TreePrefab);
                var worn = (Mesh)pack.swaps.First(r => r.asset == tree && r.path == at && r.property == "m_Mesh").themeObject;
                var look = ball.GetComponent<MeshRenderer>();
                // As big as the cracking ball at 85 %: measured on that ball's own mesh first.
                ball.SetPositionAndRotation(shell.position + Vector3.down * 0.12f, shell.rotation);
                ball.localScale = shell.localScale * 0.85f;
                ball.GetComponent<MeshFilter>().sharedMesh = worn;
                float wide = look.bounds.size.magnitude;
                // Upright: the green light on its foot stays down (the model's own up is its z).
                ball.rotation = root.transform.rotation * Quaternion.FromToRotation(Vector3.forward, Vector3.up);
                ball.localScale = Vector3.one;
                ball.GetComponent<MeshFilter>().sharedMesh = pale;
                ball.localScale = Vector3.one * (wide / look.bounds.size.magnitude);
                look.sharedMaterial = look_;
                var after = ball.GetComponent<Game.Story.CoreAfterShell>();
                if (after == null) after = ball.gameObject.AddComponent<Game.Story.CoreAfterShell>();
                var link = new SerializedObject(after);
                link.FindProperty("shell").objectReferenceValue = shell.GetComponent<Renderer>();
                link.ApplyModifiedPropertiesWithoutUndo();
                // The ball that cracks grows with the tree (user, 2026-12-26: GPT's Growth-Fix.md). Its tuned numbers stay.
                var grows = ball.GetComponent<ShellGrows>();
                if (grows == null) grows = ball.gameObject.AddComponent<ShellGrows>();
                float shake = ShakesAfter();
                grows.SetUp(shell.GetComponent<MeshRenderer>(), root.GetComponentInChildren<Animator>(true), shake);
                report.AppendLine($"  the ball grows with the tree, full before the shake after {shake:0.##} s");
                // The stem and the leaves that hold it (45 Greenheart switches them; this keeps the switch).
                report.AppendLine(ThemeGreenheartMenu.Put(root.transform, shell, ball));
                look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                ball.gameObject.SetActive(ThemeMenu.Current == ThemeState.Christmas && pack.swaps.Any(r => r.asset == tree && r.note == Note && r.component == "GameObject"));
                PrefabUtility.SaveAsPrefabAsset(root, TreePrefab);
                report.AppendLine($"  Snow_Core: {ball.GetComponent<MeshFilter>().sharedMesh.name}, {look.sharedMaterial.name}");
                return ThemeMenu.PathOf(ball, root.transform);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        // Seconds the shell waits before it shakes (its Wait and Break FSM).
        private static float ShakesAfter()
        {
            // On a copy: reading the actions loads them into the FSM.
            var copy = PrefabUtility.LoadPrefabContents(TreePrefab);
            try
            {
                foreach (var fsm in copy.GetComponentsInChildren<PlayMakerFSM>(true))
                {
                    if (fsm.FsmName != "Wait and Break") continue;
                    if (!fsm.Fsm.Initialized) fsm.Fsm.Init(fsm);
                    foreach (var state in fsm.FsmStates)
                    {
                        state.LoadActions();
                        var wait = state.Actions.OfType<HutongGames.PlayMaker.Actions.Wait>().FirstOrDefault();
                        if (wait != null) return wait.time.Value;
                    }
                }
                return 11f;
            }
            finally { PrefabUtility.UnloadPrefabContents(copy); }
        }

        private static ThemeSwap Row(string path, string component, string property, UnityEngine.Object to) =>
            new() { path = path, component = component, property = property, kind = ThemeValueKind.Object, themeObject = to, note = Note };

        private static void Import(string path, bool bones)
        {
            AssetDatabase.ImportAsset(path);
            if (AssetImporter.GetAtPath(path) is not ModelImporter model) throw new FileNotFoundException("missing " + path);
            var type = bones ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
            if (model.isReadable && !model.importAnimation && model.animationType == type && model.materialImportMode == ModelImporterMaterialImportMode.None && !model.optimizeBones) return;
            model.isReadable = true;
            model.importAnimation = model.importCameras = model.importLights = model.importBlendShapes = false;
            model.materialImportMode = ModelImporterMaterialImportMode.None;
            model.animationType = type;
            model.importNormals = ModelImporterNormals.Import;
            model.importTangents = ModelImporterTangents.None;
            if (bones) model.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            model.optimizeBones = false;
            model.SaveAndReimport();
        }

        // The small picture of colours, with a second one for what glows (the sap; the leaves a little).
        private static Material Paint(string path, bool twoSided, float glow)
        {
            var mat = ThemeNewSnowPumpkinsMenu.Paint(Glow, path); // (sets the glow picture's import too)
            mat = ThemeNewSnowPumpkinsMenu.Paint(Colours, path);
            mat.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Glow));
            mat.SetColor("_EmissionColor", new Color(glow, glow, glow));
            mat.SetFloat("_Smoothness", 0.08f);
            mat.SetFloat("_Cull", (float)(twoSided ? UnityEngine.Rendering.CullMode.Off : UnityEngine.Rendering.CullMode.Back));
            mat.doubleSidedGI = twoSided;
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
