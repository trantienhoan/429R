using Game.Gates;
using UnityEditor;
using UnityEngine;

namespace Game.PlayGround.Editor
{
    /// <summary>
    /// Tools > 429 Game > PlayGround > Fairy Ring Last Stand (user, 2026-12-08: the Fairy's ring left the game with gate 2's
    /// bowling; its new home is "Gate 1, last stand"): every dish cooked and every mini boss beaten, the seed pieces taken,
    /// the yard is cleared and the Fairy's ring lights by the pot with its weapon rack; step in and its waves come; then the
    /// pot bursts The_Seed as before. Re-runnable, prefabs only (never the scene or GAMESTAGES): Fire_Woods_n_Cauldron's
    /// Cauldron Defence gets its Fairy Ring link (Prefabs/Bowling/Fairy_Ring, made by Tools > 429 Game > Bowling > Set Up
    /// Fairy Ring) when it's empty. "Fairy Ring Last Stand Off" empties it again: straight to the win, as before (the ring's
    /// prefab stays).
    /// </summary>
    public static class FairyRingLastStandMenu
    {
        private const string Log = "[Fairy Ring Last Stand]";
        private const string SetUpItem = "Tools/429 Game/PlayGround/Fairy Ring Last Stand";
        private const string OffItem = "Tools/429 Game/PlayGround/Fairy Ring Last Stand Off";
        private const string CauldronPath = "Assets/Prefabs/PlayGround/Fire_Woods_n_Cauldron.prefab";
        private const string RingPath = "Assets/Prefabs/Bowling/Fairy_Ring.prefab";

        [MenuItem(SetUpItem)]
        public static void SetUp()
        {
            var ring = AssetDatabase.LoadAssetAtPath<GameObject>(RingPath);
            var ringPart = ring != null ? ring.GetComponent<FairyRing>() : null;
            if (ringPart == null)
            {
                Debug.LogWarning(Log + " No Fairy Ring at " + RingPath + ": run Tools > 429 Game > Bowling > Set Up Fairy Ring " +
                                 "first. Nothing changed.");
                return;
            }
            var link = CauldronLink(out var defence);
            if (link == null) return;
            if (link.objectReferenceValue != null)
            {
                Debug.Log(Log + " Already on: gate 1's last stand is " + link.objectReferenceValue.name + ".");
                return;
            }
            link.objectReferenceValue = ringPart;
            link.serializedObject.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(defence);
            AssetDatabase.SaveAssets();
            Debug.Log(Log + " On (prefabs only; no scene save needed): " + CauldronPath + " lights the Fairy's ring by the pot " +
                      "once every dish is cooked and every mini boss beaten, then the pot bursts The_Seed.");
        }

        [MenuItem(OffItem)]
        public static void Off()
        {
            var link = CauldronLink(out var defence);
            if (link == null) return;
            if (link.objectReferenceValue == null)
            {
                Debug.Log(Log + " Off already: gate 1 goes straight to the win.");
                return;
            }
            link.objectReferenceValue = null;
            link.serializedObject.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(defence);
            AssetDatabase.SaveAssets();
            Debug.Log(Log + " Off: gate 1 goes straight to the win again (the Fairy_Ring prefab stays).");
        }

        [MenuItem(SetUpItem, true)]
        [MenuItem(OffItem, true)]
        private static bool NotPlaying() => !EditorApplication.isPlaying;

        // The Cauldron Defence's Fairy Ring field on the cauldron prefab (null, with a warning, if it isn't there).
        private static SerializedProperty CauldronLink(out CauldronDefence defence)
        {
            var cauldron = AssetDatabase.LoadAssetAtPath<GameObject>(CauldronPath);
            defence = cauldron != null ? cauldron.GetComponent<CauldronDefence>() : null;
            if (defence == null)
            {
                Debug.LogWarning(Log + " No Cauldron Defence on " + CauldronPath + ": nothing changed.");
                return null;
            }
            var link = new SerializedObject(defence).FindProperty("fairyRing");
            if (link == null) Debug.LogWarning(Log + " Cauldron Defence has no Fairy Ring field (old code?): nothing changed.");
            return link;
        }
    }
}
