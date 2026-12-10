using UnityEditor;
using UnityEngine;

namespace Balls.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Gates > Set Up Gate 3 Bowling (user 2026-12-10: "Move the Bowling game to Gate 3, after Player
    /// successfully push the black ball into the hole and win the game"). Prefabs only: Ball_Valley's Ball Valley Gate gets
    /// the Bowling Arena (its 3 rounds after the black ball, far off; 1 seed piece a round won) and a piece's look, puff,
    /// chime and font (only empty ones are filled). "Gate 3 Bowling Off" empties Bowling (the gate ends as before).
    /// Since 2026-12-10 (user: "remove the vines that grown pumpkin, it's snowball bowling now, make snowball bowling keep
    /// coming from the sky, only 1 bowl road now ... pick easy normal or hard for 1 or 2 or 3 bowl road") it also makes
    /// Snowball_Bowling_Ball (Bowling_Ball as a snowball: the snowball bowling enemy's faceless mesh, the Christmas palette)
    /// and sets the Bowling_Arena up for it: its balls drop from the sky (no growing), its vines and their cups are off,
    /// the lane pick's font and sounds. "Gate 3 Bowling: Grown Pumpkins" puts the balls and vines back (not the roads).
    /// Also (user 2026-12-10: "use the Daruma run road for bowling road, make it snowy, make it cozy. Make 3 roads point N,
    /// NW and NE") the arena's look: Game.Bowling.EditorTools.SnowyBowlingMenu.Build.
    /// </summary>
    public static class ValleyBowlingMenu
    {
        private const string ValleyPath = "Assets/Prefabs/BallValley/Ball_Valley.prefab";
        private const string ArenaPath = "Assets/Prefabs/Bowling/Bowling_Arena.prefab";
        private const string PiecePath = "Assets/Prefabs/Items/Chest/Seed_Chest.prefab";
        private const string PuffPath = "Assets/Prefabs/Effects/Smoke/Smoke_Flash_Small_Puff_Green.prefab";
        private const string ChimePath = "Assets/Audio/SFX/A_magical_glowing.wav";
        private const string FontGuid = "cb4516ac98eb5854ea4d7a8f558eb4da";
        private const string BallPath = "Assets/Prefabs/Bowling/Bowling_Ball.prefab";
        private const string SnowBallPath = "Assets/Prefabs/Bowling/Snowball_Bowling_Ball.prefab";
        private const string GrowingPath = "Assets/Prefabs/Items/Breakable/pumpkin_growing.prefab";
        private const string SnowMeshPath = "Assets/Themes/Christmas/Models/Faces/Faceless_Snowballs.asset";
        private const string SnowMeshName = "pumpkin_bowling_enemy";
        private const string SnowMatPath = "Assets/Themes/Christmas/Materials/Xmas_Palette_Mat.mat";
        private const string LandPuffPath = "Assets/Themes/Christmas/Effects/Snow_Jump_Landing.prefab";
        private const string Sfx = "Assets/Audio/SFX/";

        [MenuItem("Tools/429 Game/Gates/Set Up Gate 3 Bowling")]
        public static void SetUp() => Set(true);

        [MenuItem("Tools/429 Game/Gates/Gate 3 Bowling Off")]
        public static void Off() => Set(false);

        [MenuItem("Tools/429 Game/Gates/Gate 3 Bowling: Grown Pumpkins (old)")]
        public static void GrownPumpkins() => Arena(false);

        // The arena for snowballs from the sky (Snowy) or as it was (grown pumpkins, vines).
        private static string Arena(bool snowy)
        {
            var ballPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(snowy ? SnowBall() : BallPath);
            var root = PrefabUtility.LoadPrefabContents(ArenaPath);
            string result;
            try
            {
                var supply = root.GetComponentInChildren<Game.Bowling.BowlingBallSupply>(true);
                var stage = root.GetComponent<Game.Bowling.BowlingStage>();
                if (supply == null || stage == null) return "NO ball supply / stage on " + ArenaPath;
                var so = new SerializedObject(supply);
                so.FindProperty("ballPrefab").objectReferenceValue = ballPrefab;
                so.FindProperty("fromSky").boolValue = snowy;
                so.FindProperty("growingPumpkin").objectReferenceValue = snowy ? null : AssetDatabase.LoadAssetAtPath<GameObject>(GrowingPath);
                so.FindProperty("landPuff").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(LandPuffPath);
                so.FindProperty("fallSound").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(Sfx + "whoosh.wav");
                so.FindProperty("landSound").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(Sfx + "pumpkin_face_splat.wav");
                so.ApplyModifiedPropertiesWithoutUndo();
                var st = new SerializedObject(stage);
                st.FindProperty("pickFont").objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(FontGuid));
                st.FindProperty("pickHitSound").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(Sfx + "Snowman_Punch_Cartoon_Small.wav");
                st.FindProperty("laneRiseSound").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(Sfx + "stage_swap_poof_1.wav");
                st.FindProperty("lanePuff").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(LandPuffPath);
                st.ApplyModifiedPropertiesWithoutUndo();
                // The vines and their cups (they held the grown pumpkins).
                int off = 0;
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name != "Vines" && !t.name.StartsWith("Kit Sprout ")) continue;
                    if (t.gameObject.activeSelf == !snowy) continue;
                    t.gameObject.SetActive(!snowy);
                    off++;
                }
                // The roads N / NE / NW, the Daruma run's snow road, snow on the kit, cozy (see SnowyBowlingMenu).
                string look = snowy ? Game.Bowling.EditorTools.SnowyBowlingMenu.Build(root) : null;
                PrefabUtility.SaveAsPrefabAsset(root, ArenaPath);
                result = snowy
                    ? "Bowling_Arena: snowballs (" + (ballPrefab != null ? ballPrefab.name : "NONE") + ") drop from the sky; vines and cups off (" + off + " changed); lane pick font and sounds; " + look
                    : "Bowling_Arena: grown pumpkins and vines back (" + off + " changed)";
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            Debug.Log("[Gate 3 Bowling] " + result);
            return result;
        }

        // Bowling_Ball as a snowball (made or remade each time): the faceless snowball bowling enemy's mesh (the same size as
        // the pumpkin ball's: its sphere stays) in the Christmas palette.
        private static string SnowBall()
        {
            Mesh mesh = null;
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(SnowMeshPath))
                if (o is Mesh m && m.name == SnowMeshName) mesh = m;
            var mat = AssetDatabase.LoadAssetAtPath<Material>(SnowMatPath);
            var root = PrefabUtility.LoadPrefabContents(BallPath);
            try
            {
                if (mesh == null || mat == null || !root.TryGetComponent(out MeshFilter filter) || !root.TryGetComponent(out MeshRenderer shown))
                {
                    Debug.LogWarning("[Gate 3 Bowling] No snowball mesh/material (or the ball has no mesh): the pumpkin ball stays.");
                    return BallPath;
                }
                filter.sharedMesh = mesh;
                shown.sharedMaterials = new[] { mat };
                root.name = "Snowball_Bowling_Ball";
                PrefabUtility.SaveAsPrefabAsset(root, SnowBallPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            return SnowBallPath;
        }

        private static void Set(bool on)
        {
            var root = PrefabUtility.LoadPrefabContents(ValleyPath);
            string result;
            try
            {
                var gate = root.GetComponent<BallValleyGate>();
                if (gate == null)
                {
                    Debug.LogWarning("[Gate 3 Bowling] No Ball Valley Gate on " + ValleyPath);
                    return;
                }
                if (on)
                {
                    gate.bowling = AssetDatabase.LoadAssetAtPath<GameObject>(ArenaPath);
                    if (gate.bowlingPiece == null) gate.bowlingPiece = AssetDatabase.LoadAssetAtPath<GameObject>(PiecePath);
                    if (gate.bowlingPieceEffect == null) gate.bowlingPieceEffect = AssetDatabase.LoadAssetAtPath<GameObject>(PuffPath);
                    if (gate.bowlingPieceSound == null) gate.bowlingPieceSound = AssetDatabase.LoadAssetAtPath<AudioClip>(ChimePath);
                    if (gate.bowlingFont == null)
                        gate.bowlingFont = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(FontGuid));
                    gate.bowlingLanePick = true;
                    result = gate.bowling != null
                        ? "Ball_Valley: after the black ball, Snowball Bowling (lane pick EASY 1 / NORMAL 2 / HARD 3 lanes, 3 rounds, " +
                          gate.piecesPerRound + " seed piece a round won x the lanes)"
                        : "NO Bowling_Arena at " + ArenaPath;
                }
                else
                {
                    gate.bowling = null;
                    result = "Ball_Valley: no bowling (the gate ends as before)";
                }
                EditorUtility.SetDirty(gate);
                PrefabUtility.SaveAsPrefabAsset(root, ValleyPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            if (on) result += "; " + Arena(true);
            AssetDatabase.SaveAssets();
            Debug.Log("[Gate 3 Bowling] " + result + " (prefabs only; no scene save needed).");
        }
    }
}
