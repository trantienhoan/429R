using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Enemies > Mini Boss Limp (user, 2026-12-25: "limping (a move animation when their health drop below
    /// 30%) animation for them (spider, cockroach)"): puts the clips of Models/Enemies/Limp (made by Tools/Art/Limp/limp.py
    /// from the user's own walk) on the spider's and the cockroach's Animators as the state "limp". Spider Brain plays it for
    /// mini bosses (see SpiderBrain.Limp.cs); every other bug on these Animators never does. Safe to run again.
    /// </summary>
    public static class MiniBossLimpMenu
    {
        private const string MenuPath = "Tools/429 Game/Enemies/Mini Boss Limp";
        private const string Folder = "Assets/Models/Enemies/Limp/";
        private const string StateName = "limp";
        private static readonly (string clip, string controller)[] Bugs =
        {
            ("Spider_Limp", "Assets/Prefabs/Enemies/Spider_Animator.controller"),
            ("Cockroach_Limp", "Assets/Prefabs/Enemies/Cockroach_Animator.controller"),
        };

        [MenuItem(MenuPath)]
        private static void Menu() => Run();

        [MenuItem(MenuPath, true)]
        private static bool NotPlaying() => !EditorApplication.isPlayingOrWillChangePlaymode;

        public static string Run()
        {
            var report = new StringBuilder("[Mini Boss Limp]\n");
            foreach (var (name, path) in Bugs)
            {
                var clip = Clip(Folder + name + ".fbx", name, report);
                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
                if (clip == null || controller == null) { report.AppendLine($"  {name}: no clip or no {path}"); continue; }
                var machine = controller.layers[0].stateMachine;
                var state = machine.states.Select(s => s.state).FirstOrDefault(s => s.name == StateName);
                bool made = state == null;
                if (made)
                {
                    var low = machine.states.OrderByDescending(s => s.position.y).First().position;
                    state = machine.AddState(StateName, low + new Vector3(0f, 60f));
                }
                state.motion = clip;
                state.speed = 1f;
                // (As the run beside it: what the clip doesn't move goes back to rest or stays, the same way.)
                var run = machine.states.Select(s => s.state).FirstOrDefault(s => s.name == "run");
                if (run != null) { state.writeDefaultValues = run.writeDefaultValues; state.iKOnFeet = run.iKOnFeet; }
                EditorUtility.SetDirty(controller);
                report.AppendLine($"  {controller.name}: state '{StateName}' {(made ? "added" : "set")}, {clip.length:0.00} s, loops {clip.isLooping}.");
            }
            AssetDatabase.SaveAssets();
            Debug.Log(report.ToString());
            return report.ToString();
        }

        // The model holds only a skeleton: its one clip, looping, on the same bones as the game's own.
        private static AnimationClip Clip(string path, string name, StringBuilder report)
        {
            AssetDatabase.ImportAsset(path);
            if (AssetImporter.GetAtPath(path) is not ModelImporter importer) { report.AppendLine("  no " + path); return null; }
            var takes = importer.defaultClipAnimations.Where(c => c.takeName.EndsWith(name)).ToArray();
            if (takes.Length != 1) { report.AppendLine($"  {path}: {importer.defaultClipAnimations.Length} takes, not one {name}"); return null; }
            takes[0].name = name;
            takes[0].loopTime = true;
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.preserveHierarchy = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importCameras = importer.importLights = importer.importBlendShapes = false;
            importer.animationCompression = ModelImporterAnimationCompression.KeyframeReduction;
            importer.clipAnimations = takes;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => c.name == name);
        }
    }
}
