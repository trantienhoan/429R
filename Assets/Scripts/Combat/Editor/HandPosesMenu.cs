using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Player > Hand Poses: Grip + Trigger (user, 2026-12-01: "Grid now only closes 2 fingers
    /// (smallest and middle), trigger now closes the index finger only, both grid and trigger will make a fist").
    /// The Knight hands (thumb + index, middle, pinky) get two new poses, made from the user's own clips, nothing keyed
    /// by hand:
    /// - Grip: the Fist clip with the index finger from the open (Take) clip: the middle finger, the pinky and the thumb
    ///   close, the index points; the hand turns and grows 1.8x with the grip as before.
    /// - Trigger: the open (Take) clip with the index finger from the Fist clip: only the index closes.
    /// They go into Assets/Models/Hands/Knight/Poses and onto both hand Animators' blend tree (X Grip, Y Trigger): grip
    /// only (1, 0) = Grip, trigger only (0, 1) = Trigger; open (0, 0) and the full fist (1, 1) stay. Running it again
    /// rebuilds the clips (same files, so nothing loses its link). "Back As Before" puts Fist and Pinch back on those
    /// two corners (the new clips stay, unused). Assets only: no scene change. While a hand holds something it shows
    /// the full fist anyway (Animate Hand On Input's Fist While Holding).
    /// Once the hand FBX has its own Grip and Trigger clips (exported from Exports/Hands/Hand_Poses.blend, where the
    /// user poses them: Hand_Knight_Grip / Hand_Knight_Trigger, Hand_Knight_Left_Grip / Hand_Knight_Left_Trigger), the
    /// menu puts those on the corners instead and deletes its own copies in Poses.
    /// </summary>
    public static class HandPosesMenu
    {
        private const string Folder = "Assets/Models/Hands/Knight/Poses";
        private const string Knight = "Assets/Models/Hands/Knight/";

        private static readonly Vector2 GripCorner = new Vector2(1f, 0f);
        private static readonly Vector2 TriggerCorner = new Vector2(0f, 1f);

        private struct Hand
        {
            public string side, controller, fbx, take, fist, pinch, grip, trigger;
        }

        private static readonly Hand[] Hands =
        {
            new Hand { side = "Right", controller = Knight + "Hand_Knight_Right_Animator.controller", fbx = Knight + "Hand_Right_Animations.fbx",
                       take = "Hand_Knight_Take", fist = "Hand_Knight_Fist", pinch = "Hand_Knight_Pinch",
                       grip = "Hand_Knight_Grip", trigger = "Hand_Knight_Trigger" },
            new Hand { side = "Left", controller = Knight + "Hand_Knight_Left_Animator.controller", fbx = Knight + "Hand_Left_Animations.fbx",
                       take = "Hand_Knight_Left_Take", fist = "Hand_Knight_Left_Fist", pinch = "Hand_Knight_Left_Pinch",
                       grip = "Hand_Knight_Left_Grip", trigger = "Hand_Knight_Left_Trigger" },
        };

        [MenuItem("Tools/429 Game/Player/Hand Poses: Grip + Trigger")]
        public static void Run() => Debug.Log("[Hand Poses] " + Apply(true));

        [MenuItem("Tools/429 Game/Player/Hand Poses: Back As Before")]
        public static void Back() => Debug.Log("[Hand Poses] Back as before: " + Apply(false));

        [MenuItem("Tools/429 Game/Player/Hand Poses: Grip + Trigger", true)]
        [MenuItem("Tools/429 Game/Player/Hand Poses: Back As Before", true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        /// <summary>New poses on (true) or the old Fist / Pinch back (false). Returns what it did.</summary>
        public static string Apply(bool newPoses)
        {
            var report = new List<string>();
            foreach (var hand in Hands)
            {
                var clips = LoadClips(hand.fbx);
                if (!clips.TryGetValue(hand.take, out var take) || !clips.TryGetValue(hand.fist, out var fist) ||
                    !clips.TryGetValue(hand.pinch, out var pinch))
                {
                    report.Add(hand.side + ": clips missing in " + hand.fbx);
                    continue;
                }
                var tree = TreeOf(hand.controller);
                if (tree == null)
                {
                    report.Add(hand.side + ": no blend tree in " + hand.controller);
                    continue;
                }

                Motion gripMotion = fist, triggerMotion = pinch;
                string made = "";
                string gripCopy = $"{Folder}/Hand_Knight_{hand.side}_Grip.anim", triggerCopy = $"{Folder}/Hand_Knight_{hand.side}_Trigger.anim";
                bool fromFbx = clips.TryGetValue(hand.grip, out var fbxGrip) & clips.TryGetValue(hand.trigger, out var fbxTrigger);
                if (newPoses && fromFbx)
                {
                    // The user's own poses from Hand_Poses.blend.
                    gripMotion = fbxGrip;
                    triggerMotion = fbxTrigger;
                    made = ", from the FBX";
                }
                else if (newPoses)
                {
                    int g, t;
                    gripMotion = MakeClip($"Hand_Knight_{hand.side}_Grip", fist, take, out g);
                    triggerMotion = MakeClip($"Hand_Knight_{hand.side}_Trigger", take, fist, out t);
                    made = $", clips made (index curves swapped {g} / {t})";
                }

                var children = tree.children;
                int changed = 0;
                for (int i = 0; i < children.Length; i++)
                {
                    Motion want = children[i].position == GripCorner ? gripMotion
                        : children[i].position == TriggerCorner ? triggerMotion : null;
                    if (want == null || children[i].motion == want) continue;
                    children[i].motion = want;
                    changed++;
                }
                if (changed > 0)
                {
                    tree.children = children;
                    EditorUtility.SetDirty(tree);
                    EditorUtility.SetDirty(AssetDatabase.LoadAssetAtPath<AnimatorController>(hand.controller));
                }
                // The FBX's clips took over: the menu's own copies aren't used any more.
                if (newPoses && fromFbx)
                {
                    foreach (var copy in new[] { gripCopy, triggerCopy })
                    {
                        if (AssetDatabase.LoadAssetAtPath<AnimationClip>(copy) == null) continue;
                        AssetDatabase.DeleteAsset(copy);
                        made += ", deleted " + System.IO.Path.GetFileName(copy);
                    }
                }
                report.Add($"{hand.side}: grip only = {gripMotion.name}, trigger only = {triggerMotion.name}, " +
                           $"{changed} corner(s) changed{made}");
            }
            if (newPoses && AssetDatabase.IsValidFolder(Folder) && AssetDatabase.FindAssets("", new[] { Folder }).Length == 0)
                AssetDatabase.DeleteAsset(Folder);
            AssetDatabase.SaveAssets();
            return string.Join("; ", report);
        }

        private static Dictionary<string, AnimationClip> LoadClips(string fbx)
        {
            var clips = new Dictionary<string, AnimationClip>();
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(fbx))
            {
                if (asset is AnimationClip clip && !clip.name.StartsWith("__preview")) clips[clip.name] = clip;
            }
            return clips;
        }

        private static BlendTree TreeOf(string controllerPath)
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (controller == null || controller.layers.Length == 0) return null;
            var state = controller.layers[0].stateMachine.defaultState;
            return state != null ? state.motion as BlendTree : null;
        }

        // A copy of the base clip, its index finger curves taken from the other clip. Saved over the same file when
        // it's already there, so the blend tree keeps pointing at it.
        private static AnimationClip MakeClip(string name, AnimationClip baseClip, AnimationClip indexFrom, out int swapped)
        {
            var clip = new AnimationClip { name = name, frameRate = baseClip.frameRate };
            AnimationUtility.SetAnimationClipSettings(clip, AnimationUtility.GetAnimationClipSettings(baseClip));
            var indexCurves = new Dictionary<string, AnimationCurve>();
            foreach (var binding in AnimationUtility.GetCurveBindings(indexFrom))
            {
                if (IsIndex(binding.path)) indexCurves[Key(binding)] = AnimationUtility.GetEditorCurve(indexFrom, binding);
            }

            swapped = 0;
            var bindings = AnimationUtility.GetCurveBindings(baseClip);
            var curves = new AnimationCurve[bindings.Length];
            for (int i = 0; i < bindings.Length; i++)
            {
                if (IsIndex(bindings[i].path) && indexCurves.TryGetValue(Key(bindings[i]), out var curve))
                {
                    curves[i] = curve;
                    swapped++;
                }
                else
                {
                    curves[i] = AnimationUtility.GetEditorCurve(baseClip, bindings[i]);
                }
            }
            AnimationUtility.SetEditorCurves(clip, bindings, curves);

            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder(Knight.TrimEnd('/'), "Poses");
            string path = $"{Folder}/{name}.anim";
            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(clip, path);
                return clip;
            }
            EditorUtility.CopySerialized(clip, existing);
            existing.name = name;
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(clip);
            return existing;
        }

        // The index finger's bones (f_index.01-03; palm.01 is the same in every clip).
        private static bool IsIndex(string path) => path.Substring(path.LastIndexOf('/') + 1).StartsWith("f_index.");

        private static string Key(EditorCurveBinding binding) => binding.path + "|" + binding.propertyName;
    }
}
