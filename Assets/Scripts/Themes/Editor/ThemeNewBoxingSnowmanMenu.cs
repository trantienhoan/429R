using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Game.Bonus;
using Game.FaceWorkshop.EditorTools;
using Game.Themes;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Theme > Christmas Setup > 43 New Boxing Snowman (user, 2026-12-25: "Boxing Snowman still uses old
    /// model, we need some upgrade here"): the Boxing Snowman in the new snowman boss's style, after his card
    /// (plan/art/429-Art/Enemies/Boxer.png). Safe to run again, on either theme; run it again after a new export, and after
    /// menus 18 or 22 (they put the old arm balls and faces back). "43 New Boxing Snowman Off" gives the smooth one back.
    ///
    /// Models/Boxer/New_Boxing_Snowman.fbx comes from Tools/Art/Reskin/Scripts/snowman_boxer/model.py; his paint is the
    /// boss's own 64 px picture (Snowman_Boss_Mat), so he costs no new texture.
    /// - His five balls become faceted ones of exactly the old size (the rows "Snowballs: pumpkin_1"): the colliders, and so
    ///   what a punch hits, stay as they are. Halloween's pumpkin man isn't touched.
    /// - A Santa hat with a gold crown on his head, a red scarf with two coal buttons and a champion's belt on his middle:
    ///   parts that are off on Halloween. They hang on the Jiggle parts, so they shake and fly apart with him, and the heads
    ///   of the level pick wear the hat too.
    /// - His faces are still the user's own drawings, cut to the new head (New_Boxer_Faces.asset; the Face Workshop knows
    ///   them); his arms' balls are the boss's new ones.
    /// </summary>
    public static class ThemeNewBoxingSnowmanMenu
    {
        private const string Tag = "[New Boxing Snowman]";
        private const string MenuPath = "Tools/429 Game/Theme/Christmas Setup/43 New Boxing Snowman";
        public const string Note = "New Boxing Snowman";
        private const string Was = Note + "; was ";
        private const string ManPath = "Assets/Prefabs/Bonus/Sparring/Pumpkin_Man.prefab";
        private const string Folder = ChristmasThemeSetup.ModelsFolder + "/Boxer";
        private const string ModelPath = Folder + "/New_Boxing_Snowman.fbx";
        internal const string FacesPath = Folder + "/New_Boxer_Faces.asset";
        private const string PartsPath = ChristmasThemeSetup.ModelsFolder + "/New_Snowman_Boss_Parts.fbx";
        private const string PaintPath = ChristmasThemeSetup.MaterialsFolder + "/Snowman_Boss_Mat.mat";
        private const string OldBall = ChristmasThemeSetup.ModelsFolder + "/Snowball_Plain.fbx";
        private const string OldFaces = ChristmasThemeSetup.ModelsFolder + "/Faces/Snow_Face_Patches.asset";
        private const string FacesAt = "Body/Head/Jiggle/Faces/Face_";
        private const string HatAt = "Body/Head/Jiggle", ScarfAt = "Body/Middle/Jiggle", HatName = "Snow_Hat", ScarfName = "Snow_Scarf";
        // The user's drawings (Snow_Faces.png, 4 x 4 from the top left) for Fight, Taunt, Hurt, Tired, Crazy, Scared, Dizzy: menu 22's.
        private static readonly int[] Cells = { 8, 1, 9, 10, 11, 12, 13 };

        [MenuItem(MenuPath, false, 98)]
        private static void Menu() => Build();

        [MenuItem(MenuPath + " Off", false, 99)]
        private static void OffMenu() => Off();

        [MenuItem(MenuPath, true)]
        [MenuItem(MenuPath + " Off", true)]
        private static bool NotPlaying() => !EditorApplication.isPlayingOrWillChangePlaymode;

        /// <summary>The new one on. Returns the report.</summary>
        public static string Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            var report = new StringBuilder(Tag + "\n");
            var models = ThemeNewSnowPumpkinsMenu.Import(ModelPath, "snowman_boxer/model.py");
            var paint = AssetDatabase.LoadAssetAtPath<Material>(PaintPath);
            var arm = Named(PartsPath, "Boss_Arm_Ball");
            if (paint == null || arm == null) return Log("run 33 New Snowman Boss first (his paint and arm balls).");
            var names = Enum.GetNames(typeof(PumpkinBoxer.Face));
            if (names.Length != Cells.Length) return Log($"{names.Length} faces, {Cells.Length} drawings.");
            var faces = ThemeSnowFacesMenu.SaveMeshes(FacesPath,
                names.Select((n, i) => ThemeNewSnowPumpkinsMenu.Patch(models["Boxer_Face"], Cells[i], false, "Boxer_Face_" + n)).ToList());

            ThemeNewSnowPumpkinsMenu.Edit(ManPath, root =>
            {
                Wear(root, HatAt, HatName, models["Boxer_Hat"], paint);
                Wear(root, ScarfAt, ScarfName, models["Boxer_Scarf"], paint);
                Looks(root, faces, arm, report);
                return true;
            });
            var pack = ThemeMenu.Pack(ThemeState.Christmas);
            ThemeSwap On(string at, string name) => new() { path = at + "/" + name, component = "GameObject", property = "m_IsActive", kind = ThemeValueKind.Active, themeFloat = 1f, note = $"{Note}: {name} on" };
            ThemeMenu.SetRows(pack, ManPath, new List<ThemeSwap> { On(HatAt, HatName), On(ScarfAt, ScarfName) });
            int rows = ThemeNewSnowPumpkinsMenu.Swap(pack, r => !His(r) ? null : r.property == "m_Mesh" ? models[BallFor(r.path)] : r.component == "Renderer" ? (Object)paint : null, _ => null, true, report, Was);
            Finish(pack, report);
            report.AppendLine($"  {rows} rows on the new balls, note '{Note}' (theme now {ThemeMenu.Current}); " +
                              $"{models.Where(m => m.Key != "Boxer_Face").Sum(m => m.Value.triangles.Length / 3) + models["Boxer_Shoulder"].triangles.Length / 3} triangles + {faces[0].triangles.Length / 3} of face.");
            return Log(report.ToString());
        }

        /// <summary>The smooth snowballs of before. Returns the report.</summary>
        public static string Off()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            var report = new StringBuilder(Tag + " off:\n");
            var pack = ThemeMenu.Pack(ThemeState.Christmas);
            var ball = Named(OldBall, "pumpkin_1");
            var palette = AssetDatabase.LoadAssetAtPath<Material>(ChristmasThemeSetup.PaletteMatPath);
            var arm = AssetDatabase.LoadAssetAtPath<Mesh>(ThemeSnowArmMenu.BallPath);
            var faces = Enum.GetNames(typeof(PumpkinBoxer.Face)).Select(n => Named(OldFaces, "Man_Face_" + n)).ToList();
            if (ball == null || palette == null || arm == null || faces.Any(f => f == null)) return Log("the smooth snowman's meshes are gone: nothing changed.");
            ThemeMenu.RemoveRows(pack, pack.swaps.Where(r => r.note != null && r.note.StartsWith(Note + ":")).ToList());
            int rows = ThemeNewSnowPumpkinsMenu.Swap(pack, r => !His(r) ? null : r.property == "m_Mesh" ? ball : r.component == "Renderer" ? (Object)palette : null, _ => null, false, report, Was);
            ThemeNewSnowPumpkinsMenu.Edit(ManPath, root =>
            {
                foreach (string at in new[] { HatAt + "/" + HatName, ScarfAt + "/" + ScarfName })
                    if (root.transform.Find(at) is { } part) Object.DestroyImmediate(part.gameObject);
                Looks(root, faces, arm, report);
                return true;
            });
            Finish(pack, report);
            report.AppendLine($"  {rows} rows back on the smooth ball.");
            return Log(report.ToString());
        }

        // His ball rows ("Snowballs: pumpkin_1").
        private static bool His(ThemeSwap r) => AssetDatabase.GetAssetPath(r.asset) == ManPath && r.path.StartsWith("Body/") && r.path.EndsWith("/Jiggle/Model") && r.note != null && r.note.Contains("Snowballs: pumpkin_1");

        private static string BallFor(string path) => path.Contains("Shoulder") ? "Boxer_Shoulder" : "Boxer_" + path.Split('/')[1];

        private static Mesh Named(string path, string name) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().FirstOrDefault(m => m.name == name);

        // A part that hangs on one of his shaking parts: off until the theme puts it on.
        private static void Wear(GameObject root, string at, string name, Mesh mesh, Material paint)
        {
            var on = root.transform.Find(at);
            if (on == null) throw new InvalidOperationException(ManPath + ": no " + at);
            var part = on.Find(name);
            if (part == null)
            {
                part = new GameObject(name) { layer = on.gameObject.layer }.transform;
                part.SetParent(on, false);
                part.gameObject.SetActive(false);
            }
            if (!part.TryGetComponent(out MeshFilter filter)) filter = part.gameObject.AddComponent<MeshFilter>();
            if (!part.TryGetComponent(out MeshRenderer r)) r = part.gameObject.AddComponent<MeshRenderer>();
            filter.sharedMesh = mesh;
            r.sharedMaterials = new[] { paint };
            var like = on.Find("Model").GetComponent<MeshRenderer>();
            r.shadowCastingMode = like.shadowCastingMode;
            r.receiveShadows = like.receiveShadows;
            r.lightProbeUsage = like.lightProbeUsage;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        // The drawn faces' patches and his arms' balls: both are only ever seen on Christmas.
        private static void Looks(GameObject root, IList<Mesh> faces, Mesh arm, StringBuilder report)
        {
            var names = Enum.GetNames(typeof(PumpkinBoxer.Face));
            for (int i = 0; i < names.Length; i++)
            {
                var face = root.transform.Find(FacesAt + names[i] + "/" + ThemeSnowFacesMenu.ManFaceName);
                if (face == null) { report.AppendLine("  no drawn face " + names[i] + " (22 Snowball Faces makes them)"); continue; }
                face.GetComponent<MeshFilter>().sharedMesh = faces[i];
            }
            if (!root.TryGetComponent(out SnowArmChain chain)) { report.AppendLine("  no arms (18 Boxing Snowman Arms makes them)"); return; }
            chain.ballMesh = arm;
            chain.ballMeshRadius = arm.vertices.Select(v => v.magnitude).DefaultIfEmpty(0.12f).Average();
        }

        private static void Finish(ThemePack pack, StringBuilder report)
        {
            EditorUtility.SetDirty(pack);
            AssetDatabase.SaveAssets();
            report.Append(FaceWorkshopMenu.BakeShapes());
            report.Append(FaceWorkshopMenu.RefreshAnyTheme());
            AssetDatabase.SaveAssets();
        }

        private static string Log(string text)
        {
            Debug.Log(text.StartsWith(Tag) ? text : Tag + " " + text);
            return text;
        }
    }
}
