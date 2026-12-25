using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Theme > Christmas Setup > 35 New Slimes (user, 2026-12-25: "after the boss, move on to the slime
    /// next"): every slime takes the cards' look, a jelly dome with white wings and a crystal giant with fists, a crown and
    /// a mouth full of teeth, each with 8 drawn faces that change with what it does (Slime Face). The cards show the same
    /// look for both themes, so there are no theme rows. "35 New Slimes Off" gives the old pumpkin slimes back.
    /// Safe to run again; run it again after a new export.
    ///
    /// Tools/Art/Reskin/Unity/Slimes holds New_Flying_Slime.fbx, New_Giant_Slime.fbx, Slimes_Paint.png and Slimes_Glow.png,
    /// from the user's own Blender file (Tools/Art/Reskin/429_Reskin.blend, saved; Scripts/slimes_new/export_slimes.py).
    /// - The new models take the old ones' places (Models/Enemies/Flying_Slime.fbx and Giant_Slime.fbx: same file, same part
    ///   names), so every slime follows by itself: bombers, the Rainbow Slime, Paint Bees, gate 2's pins and giants, the
    ///   PlayGround's, Ball Valley's, the bridge's, the Winter Range's, Dreamland's and the far ones in the sky. The old
    ///   files are kept beside the new ones (Old_...). Their hit boxes, colours, health and moves aren't touched.
    /// - The slimes' materials get the new picture (each keeps its own colour); a slime nobody gave a colour is the cards' blue
    ///   now. Giant_Slime_Mat isn't touched: skulls wear it too. The two giants that wore it get their own (New_..._Mat).
    /// </summary>
    public static class ThemeNewSlimesMenu
    {
        private const string Tag = "[New Slimes]";
        private const string MenuPath = "Tools/429 Game/Theme/Christmas Setup/35 New Slimes";
        private const string Source = "Tools/Art/Reskin/Unity/Slimes/";
        private const string Models = "Assets/Models/Enemies/", Pictures = "Assets/M_Textures/Flying_Slime/", Mats = "Assets/Materials/Flying_Slime/";
        private const string Paint = "Slimes_Paint.png", Glow = "Slimes_Glow.png";
        private const string BallMat = "Assets/BallValley/Resources/BALLS/Slime_Mat.mat", FlyingMat = Mats + "Flying_Slime_Mat.mat";
        private const string OldGiantMat = Mats + "Giant_Slime_Mat.mat", GiantMat = Mats + "New_Giant_Slime_Mat.mat", SmallMat = Mats + "New_Small_Slime_Mat.mat";
        private const string FlyingPrefab = "Assets/Prefabs/Enemies/Flying_Slime.prefab";
        private const string GiantPrefab = "Assets/Prefabs/Bonus/Paint_Giant_Slime.prefab", SmallPrefab = "Assets/Prefabs/Enemies/PLAYGROUND/Slime_Small.prefab";
        private static readonly string[] Files = { "Flying_Slime.fbx", "Giant_Slime.fbx" };
        private static readonly string[] Crowned = { "Slime_Candy_1", "Slime_Candy_2", "Slime_Candy_4", "Slime_Candy_5", "Slime_Candy_7", "Slime_Candy_8", "Slime_Blue", "Slime_Red", "Slime_Yellow" };
        private static readonly Color Red = new(0.89f, 0.15f, 0.18f), CardBlue = new(0f, 0.87f, 1f), CardGiant = new(0.03f, 0.64f, 1f);
        // The flying slime's own colour, as its prefab has it.
        private const string RedLine = "  colour: {r: 0.89, g: 0.15, b: 0.18, a: 1}", BlueLine = "  colour: {r: 0, g: 0.87, b: 1, a: 1}";

        [MenuItem(MenuPath, false, 82)]
        public static void Run() => EditorUtility.DisplayDialog("New Slimes", Build(), "OK");

        [MenuItem(MenuPath + " Off", false, 83)]
        public static void RunOff() => EditorUtility.DisplayDialog("New Slimes", Off(), "OK");

        [MenuItem(MenuPath, true)]
        [MenuItem(MenuPath + " Off", true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        /// <summary>The new slimes on. Returns the report.</summary>
        public static string Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            var lost = Files.Select(f => "New_" + f).Append(Paint).Append(Glow).Where(f => !File.Exists(Source + f)).ToList();
            if (lost.Count > 0) return Log("no " + string.Join(", ", lost) + " in " + Source + ": run export_slimes.py first.");
            var report = new StringBuilder(Tag + "\n");
            foreach (string f in Files)
            {
                // The old model is kept once, before anything takes its place.
                if (!File.Exists(Source + "Old_" + f)) File.Copy(Models + f, Source + "Old_" + f);
                Put(Source + "New_" + f, Models + f, report);
            }
            foreach (string f in new[] { Paint, Glow }) Put(Source + f, Pictures + f, report);
            foreach (string f in new[] { Paint, Glow })
            {
                if (AssetImporter.GetAtPath(Pictures + f) is not TextureImporter t || (t.maxTextureSize == 1024 && !t.alphaIsTransparency && t.wrapMode == TextureWrapMode.Clamp)) continue;
                t.maxTextureSize = 1024;
                t.alphaIsTransparency = false;
                t.wrapMode = TextureWrapMode.Clamp;
                t.SaveAndReimport();
            }
            foreach (var (path, own) in new[] { (GiantMat, CardGiant), (SmallMat, CardGiant) })
            {
                if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) continue;
                var m = new Material(AssetDatabase.LoadAssetAtPath<Material>(FlyingMat));
                m.SetColor("_BaseColor", own);
                AssetDatabase.CreateAsset(m, path);
            }
            int mats = Skins(Pictures + Paint, Pictures + Glow, true);
            AssetDatabase.SaveAssets();
            Swap(FlyingPrefab, RedLine, BlueLine, 1, report);
            Swap(GiantPrefab, Guid(OldGiantMat), Guid(GiantMat), 2, report);
            Swap(SmallPrefab, Guid(OldGiantMat), Guid(SmallMat), 2, report);
            report.AppendLine($"  {mats} materials wear the new picture.");
            foreach (string f in Files)
                foreach (var m in AssetDatabase.LoadAllAssetsAtPath(Models + f).OfType<Mesh>()) report.AppendLine($"  {m.name}: {m.triangles.Length / 3} triangles");
            return Log(report.ToString());
        }

        /// <summary>The old pumpkin slimes again. Returns the report.</summary>
        public static string Off()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            if (Files.Any(f => !File.Exists(Source + "Old_" + f))) return Log("the old slimes are still on.");
            var report = new StringBuilder(Tag + " off:\n");
            foreach (string f in Files) Put(Source + "Old_" + f, Models + f, report);
            int mats = Skins(Pictures + "Flying_Slime_Paint.png", Pictures + "Flying_Slime_Emission.png", false);
            AssetDatabase.SaveAssets();
            Swap(FlyingPrefab, BlueLine, RedLine, 1, report);
            Swap(GiantPrefab, Guid(GiantMat), Guid(OldGiantMat), 2, report);
            Swap(SmallPrefab, Guid(SmallMat), Guid(OldGiantMat), 2, report);
            report.AppendLine($"  {mats} materials wear the old picture.");
            return Log(report.ToString());
        }

        // Every slime material: the picture, and how it shines. Their colours are the game's: only the plain one's changes.
        private static int Skins(string paint, string glow, bool drawn)
        {
            var picture = AssetDatabase.LoadAssetAtPath<Texture2D>(paint);
            var light = AssetDatabase.LoadAssetAtPath<Texture2D>(glow);
            if (picture == null || light == null) throw new InvalidOperationException("no " + paint + " or " + glow);
            var crowned = Crowned.Select(n => Mats + n + "_Mat.mat").ToList();
            var all = crowned.Concat(new[] { FlyingMat, Mats + "Rainbow_Slime_Lit_Mat.mat", BallMat }).ToList();
            // (The new ones keep the new picture always: nothing wears them once it's off.)
            if (drawn) all.AddRange(new[] { GiantMat, SmallMat });
            foreach (string path in all)
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(path) ?? throw new InvalidOperationException("no " + path);
                m.SetTexture("_BaseMap", picture);
                m.SetTexture("_EmissionMap", light);
                float strength = drawn ? 1.15f : 1.6f;
                m.SetColor("_EmissionColor", new Color(strength, strength, strength, 1f));
                m.SetFloat("_DrawnShine", drawn ? 0.35f : 1f);
                // (Slime Face puts the crown on in the game; this is how the giants look in the Editor.)
                m.SetFloat("_Crown", drawn && (crowned.Contains(path) || path == GiantMat) ? 1f : 0f);
                if (path == FlyingMat) m.SetColor("_BaseColor", drawn ? CardBlue : Red);
                EditorUtility.SetDirty(m);
            }
            return all.Count;
        }

        // A file in another's place: its .meta (so everything that uses it) stays.
        private static void Put(string from, string to, StringBuilder report)
        {
            if (File.Exists(to) && File.ReadAllBytes(from).SequenceEqual(File.ReadAllBytes(to))) return;
            File.Copy(from, to, true);
            AssetDatabase.ImportAsset(to, ImportAssetOptions.ForceUpdate);
            report.AppendLine("  " + to);
        }

        // In the file itself, so nothing else in the prefab is written again (and its places for the old eyes and stem stay
        // for Off).
        private static void Swap(string path, string from, string to, int times, StringBuilder report)
        {
            string text = File.ReadAllText(path);
            int found = text.Split(new[] { from }, StringSplitOptions.None).Length - 1;
            if (found == 0) return;
            if (found != times) throw new InvalidOperationException($"{path}: {found} times '{from}', {times} expected");
            File.WriteAllText(path, text.Replace(from, to));
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            report.AppendLine("  " + path);
        }

        private static string Guid(string path) => AssetDatabase.AssetPathToGUID(path) is { Length: 32 } g ? g : throw new InvalidOperationException("no " + path);

        private static string Log(string text)
        {
            Debug.Log(text.StartsWith(Tag) ? text : Tag + " " + text);
            return text;
        }
    }
}
