using Game.Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Combat > Harder Flying Jab (user 2026-11-29: "check jabbing condition, right now it's feel too
    /// easy to fly out punches"). A jab flew at 2.6 m/s with Boxing gloves (3.2 with the others) and 15 cm of travel, so
    /// a quick poke threw a fist. This sets the open scene's Fists (both hands) so only a faster, longer jab flies (Fly
    /// Speed, Jab Travel): Boxing 3.4 m/s and 22 cm, other gloves 4 m/s and 25 cm (Boxing stays the easier pair). What
    /// counts as a jab (it lands as hard as a flying one, Perfect Jab grading) stays at Jab Speed 2.6 / Hard Jab Speed 3.2.
    /// Save the scene afterwards. Re-runnable; "Back As Before" lets every jab fly again (15 cm was the old least travel).
    /// </summary>
    public static class HarderJabMenu
    {
        private const string Tag = "[Harder Jab]";
        private static readonly (string field, float harder, float before)[] Values =
        {
            ("jabSpeed", 2.6f, 2.6f),
            ("hardJabSpeed", 3.2f, 3.2f),
            ("flySpeed", 3.4f, 2.6f),
            ("jabTravel", 0.22f, 0.15f),
            ("hardFlySpeed", 4f, 3.2f),
            ("hardJabTravel", 0.25f, 0.15f),
        };

        [MenuItem("Tools/429 Game/Combat/Harder Flying Jab")]
        public static void Harder() => Debug.Log(Apply(true));

        [MenuItem("Tools/429 Game/Combat/Harder Flying Jab: Back As Before")]
        public static void Before() => Debug.Log(Apply(false));

        [MenuItem("Tools/429 Game/Combat/Harder Flying Jab", true)]
        [MenuItem("Tools/429 Game/Combat/Harder Flying Jab: Back As Before", true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        public static string Apply(bool harder)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return $"{Tag} Stop play mode first.";
            int fists = 0, changed = 0;
            foreach (var fist in Resources.FindObjectsOfTypeAll<Fist>())
            {
                if (fist == null || EditorUtility.IsPersistent(fist) || !fist.gameObject.scene.IsValid()) continue;
                fists++;
                var so = new SerializedObject(fist);
                foreach (var (field, h, b) in Values)
                {
                    var property = so.FindProperty(field);
                    if (property != null) property.floatValue = harder ? h : b;
                }
                if (!so.ApplyModifiedProperties()) continue;
                changed++;
                EditorSceneManager.MarkSceneDirty(fist.gameObject.scene);
            }
            if (fists == 0) return $"{Tag} No Fist in the open scene (open 2 Game Scene).";
            string set = harder ? "a jab flies at Boxing 3.4 m/s + 22 cm, other gloves 4 m/s + 25 cm" : "back as before: every jab flies (Boxing 2.6 m/s, other gloves 3.2 m/s, 15 cm)";
            return $"{Tag} {fists} fists, {changed} changed: {set}." + (changed > 0 ? " Save the scene." : "");
        }
    }
}
