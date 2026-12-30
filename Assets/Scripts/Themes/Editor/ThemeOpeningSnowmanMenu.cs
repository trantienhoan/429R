using System.Linq;
using System.Text;
using Game.Enemies;
using Game.Themes;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Theme > Christmas Setup > 33b Opening Snowman On The Ground (plan 2026-12-30: "the intro snowman
    /// hovers"): in the opening, standing still, the narrow tip of his bottom ball was 6 to 8 cm above the ground and the
    /// ball's flat corners 29 to 34 cm (at his size there, 8). Now that ball is 7 % bigger round its own middle, so the
    /// corners are on the ground and the tip is in the snow.
    /// - New_Snowman_Boss_Opening.asset: a copy of New_Snowman_Boss_Z.asset (33 New Snowman Boss) with only the points on his
    ///   Hips bone moved. Nothing runs in the game for it and no move can undo it.
    /// - Only the theme's model row of Opening_Battle uses it, and Snow Boss Body there gets the ball's new size (his arms stay
    ///   out of it). The boss of the fight, his colliders and Halloween's pumpkin keep theirs.
    /// Safe to run again. 33 New Snowman Boss runs it at its end; "33b ... Off" gives the opening the fight's model back.
    /// </summary>
    public static class ThemeOpeningSnowmanMenu
    {
        private const string Tag = "[Opening Snowman]";
        private const string MenuPath = "Tools/429 Game/Theme/Christmas Setup/33b Opening Snowman On The Ground";
        private const string Opening = "Assets/Resources/Opening_Battle.prefab", Fight = "Assets/Prefabs/Enemies/pumpkin_boss_Z.prefab";
        private const string FightMesh = ChristmasThemeSetup.ModelsFolder + "/New_Snowman_Boss_Z.asset";
        private const string OpeningMesh = ChristmasThemeSetup.ModelsFolder + "/New_Snowman_Boss_Opening.asset";
        private const string BodyName = "pumpkin_boss", BallBone = "Hips";
        // How much bigger the bottom ball is. Standing, its corners were up to 338 mm over the ground, 4.82 m under the ball's
        // middle: 1 + 338 / 4820.
        private const float Grow = 1.07f;

        [MenuItem(MenuPath, false, 80)]
        private static void Menu() => Build();

        [MenuItem(MenuPath + " Off", false, 81)]
        private static void OffMenu() => Off();

        [MenuItem(MenuPath, true)]
        [MenuItem(MenuPath + " Off", true)]
        private static bool NotPlaying() => !EditorApplication.isPlayingOrWillChangePlaymode;

        /// <summary>The bottom ball on the ground. Returns the report.</summary>
        public static string Build() => Set(true);

        /// <summary>The fight's model in the opening again. Returns the report.</summary>
        public static string Off() => Set(false);

        private static string Set(bool on)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            var report = new StringBuilder(Tag + (on ? "\n" : " off:\n"));
            var pack = ThemeMenu.Pack(ThemeState.Christmas);
            var fightMesh = AssetDatabase.LoadAssetAtPath<Mesh>(FightMesh);
            var openingMesh = AssetDatabase.LoadAssetAtPath<Mesh>(OpeningMesh);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Opening);
            var skin = prefab != null ? prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(r => r.name == BodyName) : null;
            var path = skin != null ? ThemeMenu.PathOf(skin.transform, prefab.transform) : "";
            var row = pack.swaps.FirstOrDefault(r => r.asset == prefab && r.path == path && r.component == nameof(SkinnedMeshRenderer) && r.property == "m_Mesh");
            if (fightMesh == null || skin == null || row == null || (row.themeObject != fightMesh && (openingMesh == null || row.themeObject != openingMesh)))
                return Log("the opening doesn't have the new snowman (33 New Snowman Boss makes him); nothing changed.");

            if (on) openingMesh = Bigger(fightMesh, skin.bones, openingMesh, report);
            if (openingMesh == null && on) return Log(report.ToString());
            ThemeMenu.SetMesh(pack, Opening, path, on ? openingMesh : fightMesh, row.note);
            var fight = AssetDatabase.LoadAssetAtPath<GameObject>(Fight).GetComponentInChildren<SnowBossBody>(true);
            ThemeNewSnowPumpkinsMenu.Edit(Opening, root =>
            {
                var body = root.GetComponentInChildren<SnowBossBody>(true);
                if (body == null || fight == null) { report.AppendLine("  no Snow Boss Body: his arms keep the old distance"); return false; }
                float across = fight.belly.across * (on ? Grow : 1f), up = fight.belly.up * (on ? Grow : 1f);
                if (Mathf.Approximately(body.belly.across, across) && Mathf.Approximately(body.belly.up, up)) return false;
                body.belly.across = across;
                body.belly.up = up;
                return true;
            });
            AssetDatabase.SaveAssets();
            report.AppendLine($"  {Opening}: {(on ? openingMesh.name : fightMesh.name)} (theme now {ThemeMenu.Current}).");
            return Log(report.ToString());
        }

        // The fight's model with its bottom ball (every point on the Hips bone) this much bigger round the ball's middle.
        private static Mesh Bigger(Mesh from, Transform[] bones, Mesh into, StringBuilder report)
        {
            int ball = System.Array.FindIndex(bones, b => b != null && b.name == BallBone);
            var weights = from.boneWeights;
            var points = from.vertices;
            var on = Enumerable.Range(0, points.Length).Where(i => weights[i].boneIndex0 == ball && weights[i].weight0 > 0.99f).ToArray();
            if (ball < 0 || on.Length == 0) { report.AppendLine("  no points on the " + BallBone + " bone; nothing changed"); return null; }
            var box = new Bounds(points[on[0]], Vector3.zero);
            foreach (int i in on) box.Encapsulate(points[i]);
            foreach (int i in on) points[i] = box.center + (points[i] - box.center) * Grow;
            var made = Object.Instantiate(from);
            made.name = from.name;
            made.vertices = points;
            made.RecalculateBounds();
            // (Kept in the same file, so what points at it goes on doing so.)
            if (into == null) AssetDatabase.CreateAsset(into = made, OpeningMesh);
            else
            {
                EditorUtility.CopySerialized(made, into);
                // (Written once more: a copied model's picture is only renewed by that, or by starting Unity again.)
                into.vertices = points;
                into.UploadMeshData(false);
                Object.DestroyImmediate(made);
                EditorUtility.SetDirty(into);
            }
            report.AppendLine($"  {OpeningMesh}: {on.Length} of {points.Length} points, {Grow} x round {box.center:F3}; lowest {box.min.y:F3} -> {box.center.y + (box.min.y - box.center.y) * Grow:F3}.");
            return into;
        }

        private static string Log(string text)
        {
            Debug.Log(text.StartsWith(Tag) ? text : Tag + " " + text);
            return text;
        }
    }
}
