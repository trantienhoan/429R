using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Player > Hand Poses: Hand Stays Still (user 2026-12-03: "check grid and trigger button animation,
    /// the hand get bigger, which is not intended", then "Every animation seems to move the hand instead of 1 place. The
    /// hand should always stay, only fingers move"; their rule since 2026-11-29: squeezing never grows the hand).
    /// The hand FBX's pose clips (Take = open, Trigger, Grip, Fist; 0.17 s, held on their last frame) also turn the hand
    /// bone (hand.R / hand.L) 20-35 degrees, and Grip and Fist scale it to 1.82. This makes a copy of every clip on both
    /// hand blend trees (Models/Hands/Knight/Poses/&lt;clip&gt;_HandStill.anim) with every finger curve as it was and the
    /// hand bone held where the open hand (Take) ends: the same turn and place in every pose, scale 1. So the hand stays
    /// put and only the fingers move. The gloves follow the hand bone, so they stay put too.
    /// Re-runnable (the copies are rebuilt in place; the old _NoGrowth copies of the first fix are replaced and deleted).
    /// "Hand Poses: FBX Clips Back" puts the FBX clips back. A later "Hand Poses: Grip + Trigger" also puts the FBX clips
    /// back: run this again after it.
    /// </summary>
    public static class HandStillMenu
    {
        private const string Folder = "Assets/Models/Hands/Knight/Poses";
        private const string Suffix = "_HandStill";
        private const string OldSuffix = "_NoGrowth";
        private static readonly string[] Controllers =
        {
            "Assets/Models/Hands/Knight/Hand_Knight_Right_Animator.controller",
            "Assets/Models/Hands/Knight/Hand_Knight_Left_Animator.controller",
        };
        private static readonly string[] Fbxs =
        {
            "Assets/Models/Hands/Knight/Hand_Right_Animations.fbx",
            "Assets/Models/Hands/Knight/Hand_Left_Animations.fbx",
        };

        [MenuItem("Tools/429 Game/Player/Hand Poses: Hand Stays Still (fingers only)")]
        public static void Still() => Debug.Log("[Hand Poses] Hand stays still: " + Apply(true));

        [MenuItem("Tools/429 Game/Player/Hand Poses: FBX Clips Back")]
        public static void Back() => Debug.Log("[Hand Poses] FBX clips back: " + Apply(false));

        [MenuItem("Tools/429 Game/Player/Hand Poses: Hand Stays Still (fingers only)", true)]
        [MenuItem("Tools/429 Game/Player/Hand Poses: FBX Clips Back", true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        public static string Apply(bool still)
        {
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Models/Hands/Knight", "Poses");
            var originals = new Dictionary<string, AnimationClip>();
            foreach (var fbx in Fbxs)
                foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(fbx))
                    if (asset is AnimationClip clip && !clip.name.StartsWith("__preview")) originals[clip.name] = clip;

            var report = new List<string>();
            var oldCopies = new List<string>();
            foreach (var path in Controllers)
            {
                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
                var state = controller != null && controller.layers.Length > 0 ? controller.layers[0].stateMachine.defaultState : null;
                var tree = state != null ? state.motion as BlendTree : null;
                if (tree == null) { report.Add(System.IO.Path.GetFileName(path) + ": no blend tree"); continue; }
                var children = tree.children;

                // Each corner's FBX clip (whatever copy sits there now).
                var sources = new AnimationClip[children.Length];
                for (int i = 0; i < children.Length; i++)
                {
                    var clip = children[i].motion as AnimationClip;
                    if (clip == null) continue;
                    string baseName = clip.name;
                    foreach (var suffix in new[] { Suffix, OldSuffix })
                        if (baseName.EndsWith(suffix)) baseName = baseName.Substring(0, baseName.Length - suffix.Length);
                    if (clip.name.EndsWith(OldSuffix)) oldCopies.Add(AssetDatabase.GetAssetPath(clip));
                    sources[i] = originals.TryGetValue(baseName, out var original) ? original : clip;
                }

                // The rest: the open hand (the corner at Grip 0, Trigger 0), where its clip ends.
                AnimationClip rest = null;
                for (int i = 0; i < children.Length; i++)
                    if (sources[i] != null && children[i].position.sqrMagnitude < 1e-6f) rest = sources[i];
                if (rest == null) { report.Add(controller.name + ": no open-hand clip at (0,0)"); continue; }

                var done = new List<string>();
                for (int i = 0; i < children.Length; i++)
                {
                    if (sources[i] == null) continue;
                    var want = still ? StillCopy(sources[i], rest) : sources[i];
                    if (children[i].motion == want) continue;
                    children[i].motion = want;
                    done.Add(want.name);
                }
                if (done.Count > 0)
                {
                    tree.children = children;
                    EditorUtility.SetDirty(tree);
                    EditorUtility.SetDirty(controller);
                }
                report.Add($"{controller.name}: {(done.Count > 0 ? string.Join(", ", done) : "nothing to change")}");
            }
            AssetDatabase.SaveAssets();
            // The first fix's copies (scale only) are used by nothing now.
            foreach (var old in oldCopies)
                if (!string.IsNullOrEmpty(old) && old.StartsWith(Folder) && AssetDatabase.DeleteAsset(old)) report.Add("deleted " + System.IO.Path.GetFileName(old));
            return string.Join("; ", report);
        }

        // The hand bone itself (hand.R / hand.L), not a finger under it.
        private static bool IsHand(EditorCurveBinding binding)
        {
            string bone = binding.path.Substring(binding.path.LastIndexOf('/') + 1);
            return bone.StartsWith("hand.");
        }

        // Every curve copied; the hand bone's held flat at the rest clip's last value (scale at 1). Saved over the same
        // file when it's there already.
        private static AnimationClip StillCopy(AnimationClip source, AnimationClip rest)
        {
            string path = $"{Folder}/{source.name}{Suffix}.anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            bool fresh = clip == null;
            if (fresh) clip = new AnimationClip();
            else clip.ClearCurves();
            clip.name = source.name + Suffix;
            clip.frameRate = source.frameRate;
            AnimationUtility.SetAnimationClipSettings(clip, AnimationUtility.GetAnimationClipSettings(source));
            foreach (var binding in AnimationUtility.GetCurveBindings(source))
            {
                var curve = AnimationUtility.GetEditorCurve(source, binding);
                if (IsHand(binding))
                {
                    float value;
                    if (binding.propertyName.StartsWith("m_LocalScale")) value = 1f;
                    else
                    {
                        var restCurve = AnimationUtility.GetEditorCurve(rest, binding);
                        value = restCurve != null && restCurve.length > 0 ? restCurve.keys[restCurve.length - 1].value
                                                                         : curve.keys[curve.length - 1].value;
                    }
                    var keys = curve.keys;
                    for (int k = 0; k < keys.Length; k++) { keys[k].value = value; keys[k].inTangent = 0f; keys[k].outTangent = 0f; }
                    curve = new AnimationCurve(keys);
                }
                AnimationUtility.SetEditorCurve(clip, binding, curve);
            }
            if (fresh) AssetDatabase.CreateAsset(clip, path);
            else EditorUtility.SetDirty(clip);
            return clip;
        }
    }
}
