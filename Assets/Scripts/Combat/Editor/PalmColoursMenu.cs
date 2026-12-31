using System.Collections.Generic;
using Game.Combat;
using Game.Inventory;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// User 2026-12-30 (plan/game/429-Roach-Wings-and-Candy-Power.md): the palm power has the colour of the sweet eaten most.
    /// Tools > 429 Game > Player > Set Up Palm Colours (re-runnable; no scene and no prefab changes):
    /// - Resources/Palm Colours: made once; a re-run copies the six colours from Data/Inventory/Candy_Colours again (each row
    ///   found by its candy's prefab) and leaves the other numbers alone.
    /// - Two soft grey materials for the edge round the white one, copies of the beam's own.
    /// - Prefabs/Player/Palm_Beam_Hit: a variant of Fairy_Dart_Hit with Palm Splash, the sparks where the beam hits.
    /// To go back: untick On in Resources/Palm Colours.
    /// </summary>
    public static class PalmColoursMenu
    {
        private const string AssetPath = "Assets/Resources/Palm Colours.asset";
        private const string PalettePath = "Assets/Data/Inventory/Candy_Colours.asset";
        private const string DartHit = "Assets/Prefabs/Player/Fairy_Dart_Hit.prefab";
        private const string BeamHit = "Assets/Prefabs/Player/Palm_Beam_Hit.prefab";
        private const string Looks = "Assets/Data/Effects/Fairy Hands/";

        [MenuItem("Tools/429 Game/Player/Set Up Palm Colours")]
        public static void SetUp()
        {
            var palette = AssetDatabase.LoadAssetAtPath<CandyColours>(PalettePath);
            if (palette == null)
            {
                Debug.LogError($"[Palm Colours] {PalettePath} is missing.");
                return;
            }
            var set = AssetDatabase.LoadAssetAtPath<PalmColourSettings>(AssetPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<PalmColourSettings>();
                AssetDatabase.CreateAsset(set, AssetPath);
            }
            var rows = new List<PalmColourSettings.Row>();
            var notes = new List<string>();
            foreach (int number in CandyKinds.Numbers)
            {
                var candy = AssetDatabase.LoadAssetAtPath<GameObject>(CandyKinds.PathOf(number));
                bool found = false;
                foreach (var row in palette.Rows)
                {
                    if (candy == null || row.candy != candy) continue;
                    rows.Add(new PalmColourSettings.Row { candy = number, colourName = row.colourName, colour = row.colour });
                    notes.Add($"Candy_{number} {CandyKinds.StatOf(number)} = {row.colourName} #{ColorUtility.ToHtmlStringRGB(row.colour)}");
                    found = true;
                }
                if (!found) notes.Add($"WARNING: Candy_{number} has no row in the palette (white)");
            }
            set.rows = rows.ToArray();
            if (set.edgeLine == null) set.edgeLine = Edge("Fairy Beam Line", "Palm Edge Line");
            if (set.edgeSoft == null) set.edgeSoft = Edge("Fairy Beam Soft", "Palm Edge Soft");
            if (set.splash == null) set.splash = Splash();
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Palm Colours] {string.Join("; ", notes)}");
        }

        [MenuItem("Tools/429 Game/Player/Set Up Palm Colours", true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        private static GameObject Splash()
        {
            var made = AssetDatabase.LoadAssetAtPath<GameObject>(BeamHit);
            if (made != null) return made;
            var from = AssetDatabase.LoadAssetAtPath<GameObject>(DartHit);
            if (from == null) return null;
            var copy = (GameObject)PrefabUtility.InstantiatePrefab(from);
            try
            {
                copy.AddComponent<PalmSplash>();
                return PrefabUtility.SaveAsPrefabAsset(copy, BeamHit);
            }
            finally { Object.DestroyImmediate(copy); }
        }

        // The beam's own shape, laid over what's behind it instead of added to it, and drawn just before the glow.
        private static Material Edge(string of, string name)
        {
            var made = AssetDatabase.LoadAssetAtPath<Material>(Looks + name + ".mat");
            if (made != null) return made;
            var from = AssetDatabase.LoadAssetAtPath<Material>(Looks + of + ".mat");
            if (from == null) return null;
            made = new Material(from);
            made.SetFloat("_Blend", 0f);
            made.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            made.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            made.renderQueue = 2999;
            AssetDatabase.CreateAsset(made, Looks + name + ".mat");
            return made;
        }
    }
}
