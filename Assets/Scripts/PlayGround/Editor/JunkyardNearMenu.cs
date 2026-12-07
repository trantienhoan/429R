using UnityEditor;
using UnityEngine;

namespace Game.PlayGround.Editor
{
    /// <summary>
    /// Gate 1's junk close round the pot, and the pot's fire as the only main light (user, 2026-12-07: "stuffs are getting
    /// spawned too far from center of the game field ... too much space to move is really annoying, check them mountains
    /// of junk stuffs, limit the distant from them to the center, the nearer they are, the more stuffs to drop, the further
    /// they are, the less stuffs drop there. Make the only main light in gate 1 is the one with the cooking cauldron.").
    /// Prefab only (Play_Ground_Z's Junk Piles and Junkyard Yard), never the scene; re-runnable.
    /// - Junk Piles: the start's mountains AND the purple hole's rain in a ring 6.5-12 m round the junk's middle (the pot;
    ///   before it's out the start chest's spot, where it pops out; the fire lights about 10 m round the pot), the rain at
    ///   that ring's barest spot (no longer 9-18 m from the player,
    ///   wherever they walked), mountains 8 m apart, 5 m from the player; the nearer the middle the more junk: 1.4x the
    ///   stacks, fill and rain at 6.5 m, down in a straight line to 0.5x at 12 m.
    /// - Junkyard Yard: Other Lights 0: the PlayGround's own overhead lamp is off while the yard is out; the candles' lamps
    ///   (from the junk and the props) keep a small glow (user: "Small glows"): Candle Glow 0.6 of their flicker, reaching
    ///   2 m at most. The fire's light over the pot is the only main light (seeds, gear, effects, the fairy's keep theirs).
    /// "...Off" puts the old numbers back (8-26 m, 9 m apart, all the same size, lamps at a quarter, the candles' own
    /// reach); the rain stays round the pot (the player-based rain is gone from the code).
    /// </summary>
    public static class JunkyardNearMenu
    {
        private const string Log = "[Junkyard Near]";
        private const string PlayGroundPath = "Assets/Prefabs/Bases/Play_Ground_Z.prefab";

        [MenuItem("Tools/429 Game/PlayGround/Junkyard Near The Pot + One Light")]
        public static void On() => Run(true);

        [MenuItem("Tools/429 Game/PlayGround/Junkyard Near The Pot + One Light Off")]
        public static void Off() => Run(false);

        private static void Run(bool near)
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError($"{Log} Stop play mode first; nothing changed.");
                return;
            }
            var root = PrefabUtility.LoadPrefabContents(PlayGroundPath);
            string done;
            try
            {
                var piles = root.GetComponent<JunkPiles>();
                var yard = root.GetComponent<JunkyardYard>();
                if (piles == null || yard == null)
                {
                    Debug.LogError($"{Log} Play_Ground_Z has no Junk Piles / Junkyard Yard (run Set Up Junkyard first); nothing changed.");
                    return;
                }
                done = Apply(piles, yard, near);
                PrefabUtility.SaveAsPrefabAsset(root, PlayGroundPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"{Log} {(near ? "ON" : "OFF")}: {done}");
        }

        /// <summary>Sets the near (or the old) numbers on these two (also used by Set Up Junkyard, so a re-run keeps them).</summary>
        public static string Apply(JunkPiles piles, JunkyardYard yard, bool near)
        {
            var so = new SerializedObject(piles);
            var ring = near ? new Vector2(6.5f, 12f) : new Vector2(8f, 26f);
            so.FindProperty("pileRing").vector2Value = ring;
            so.FindProperty("rainRing").vector2Value = ring;
            so.FindProperty("pileSpacing").floatValue = near ? 8f : 9f;
            so.FindProperty("clearOfPlayer").floatValue = near ? 5f : 4f;
            so.FindProperty("nearFarSize").vector2Value = near ? new Vector2(1.4f, 0.5f) : Vector2.one;
            // Before the pot is out the junk's middle is the start chest's spot (where the pot pops out); Off: the yard's middle.
            so.FindProperty("potSpot").stringValue = near ? "Cauldron_Pos" : "";
            so.ApplyModifiedPropertiesWithoutUndo();

            var yardSo = new SerializedObject(yard);
            yardSo.FindProperty("otherLights").floatValue = near ? 0f : 0.25f;
            yardSo.FindProperty("candleGlow").floatValue = near ? 0.6f : 0.25f;
            yardSo.FindProperty("candleRange").floatValue = near ? 2f : 0f;
            var names = yardSo.FindProperty("lampNames");
            string[] words = { "Candle", "Chandelier", "Lamp", "Lantern", "Torch", "Pole_Light" };
            names.arraySize = words.Length;
            for (int i = 0; i < words.Length; i++) names.GetArrayElementAtIndex(i).stringValue = words[i];
            yardSo.ApplyModifiedPropertiesWithoutUndo();

            return near
                ? "Junk Piles: mountains + rain 6.5-12 m round the pot (the start chest spot before it is out; rain at the barest spot), 8 m apart, 5 m from the player, " +
                  "1.4x junk at 6.5 m -> 0.5x at 12 m; Junkyard Yard: Other Lights 0 (the PlayGround's lamp off), Candle Glow 0.6 + " +
                  "Candle Range 2 m (small glows): the fire is the only main light"
                : "Junk Piles: mountains + rain 8-26 m round the pot, 9 m apart, 4 m from the player, all the same size; " +
                  "Junkyard Yard: Other Lights 0.25, Candle Glow 0.25, Candle Range 0 (their own)";
        }
    }
}
