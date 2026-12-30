using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Weapons > Put Grips In The Fist, and its Off (plan 429-Claude-Intro-Fairy-Grips, 2026-12-30).
    /// A held weapon's Attach comes to the controller's own point, and the fist that's seen is 8 cm behind that. So the bat, the
    /// frying pan, the wooden sword and the wooden shield floated in front of the hand. Their Attach goes that much further out,
    /// so the handle is in the palm. Nothing turns: they point where they pointed. Snap To Collider goes off with it, or the
    /// second hand would turn them when it takes hold (it already did that to the shield).
    /// Only weapons with a handle the fist can close round. Not here: the thick ones (broom, candy cane, tool hammer), the bow and
    /// the guns (see plan/game/429-Intro-Fairy-Grips-for-GPT.md), and the legendary sword and shield, which have Hand On Handle.
    /// </summary>
    public static class GripInTheFistMenu
    {
        private const string Menu = "Tools/429 Game/Weapons/Put Grips In The Fist", MenuOff = Menu + " (Off)";
        private const string Folder = "Assets/Prefabs/Weapon/";

        // The palm, from the controller's own point: right, up, forward, in metres (as in Hand On Handle).
        private static readonly Vector3 Palm = new(0f, 0.02f, -0.077f);

        // What the hand closes on: the middle of the handle, and where the Attach was before. (The shield's is behind its strap: the
        // strap lies on the wood, with no room for fingers.)
        private static readonly (string name, Vector3 handle)[] Weapons =
        {
            ("Weapon_Baseball_Bat", new Vector3(0f, 0.12f, 0f)),
            ("Weapon_Frying_Pan", new Vector3(0f, 0.12f, 0f)),
            ("Weapon_Wooden_Sword", new Vector3(0f, 0.0866592f, 0.0010870136f)),
            ("Weapon_Wooden_Shield", new Vector3(0.07776543f, 0f, 0f)),
        };

        [MenuItem(Menu)]
        public static void On() => Run(true);

        [MenuItem(MenuOff)]
        public static void Off() => Run(false);

        [MenuItem(Menu, true)]
        [MenuItem(MenuOff, true)]
        private static bool CanRun() => !EditorApplication.isPlaying;

        /// <summary>For the menus that build these weapons: their Attach is on the handle, and goes out so that the fist is.</summary>
        internal static void IntoTheFist(XRGrabInteractable grab)
        {
            var attach = grab.attachTransform;
            attach.localPosition -= attach.localRotation * Palm;
            Snap(grab, false);
        }

        private static void Run(bool on)
        {
            if (PrefabStageUtility.GetCurrentPrefabStage() != null)
            {
                Debug.LogError("[Grips In The Fist] Close the prefab you're editing (Prefab Mode) first, then run it again.");
                return;
            }
            var notes = new List<string>();
            foreach (var (name, handle) in Weapons)
            {
                var path = Folder + name + ".prefab";
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var grab = root.GetComponent<XRGrabInteractable>();
                    grab.attachTransform.localPosition = handle;
                    if (on) IntoTheFist(grab);
                    else Snap(grab, true);
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    notes.Add($"{name} {grab.attachTransform.localPosition.ToString("F4")}");
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            Debug.Log($"[Grips In The Fist] {(on ? "On" : "Off")}: " + string.Join("; ", notes) + ".");
        }

        private static void Snap(XRGrabInteractable grab, bool on)
        {
            var settings = new SerializedObject(grab);
            settings.FindProperty("m_SnapToColliderVolume").boolValue = on;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
