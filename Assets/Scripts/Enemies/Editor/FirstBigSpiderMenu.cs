using System.Collections.Generic;
using Game.Enemies;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Enemies > First Big Spider: Easier / As Before. The user, 2026-12-25: "make the first big spider
    /// easier for new players, a bit slower and less damage". The Storage's mini boss (Spider_Boss) beat the test player
    /// four times out of four: its jump took 25-50 of about 140 health and shoved them 5.6 m, over the edge of the
    /// 9 m floor, which costs 55 more.
    /// With that it still won five out of five, the last time with 31 of its 121 health left: so a quarter less health too.
    /// Sets seven numbers on Spider_Boss. Its variants (the Bedroom's Spider_Boss_PumpkinButt, Spider_Giant) keep the
    /// numbers they have now. Its looks and little spiders don't change. Re-runnable; run it again after
    /// Bug Bite Damage or Balance 2026-11-10 > Enemies, which set some of the same numbers.
    /// </summary>
    public static class FirstBigSpiderMenu
    {
        private const string Folder = "Assets/Prefabs/Enemies/Enemies_Smarter/";
        private const string Spider = "Spider_Boss";
        private static readonly string[] Bigger = { "Spider_Boss_PumpkinButt", "Spider_Giant" };
        private const string Jump = "Pounce";

        // The number, easier, as before.
        private static readonly (string path, float easier, float before)[] Numbers =
        {
            ("boss.speed", 1f, 1.17f),          // walks and runs 15% slower
            ("boss.windUp", 1.6f, 1.3f),        // 0.96 s of warning before a blow, not 0.78
            ("boss.rest", 0.6f, 0.4f),          // rests half as long again between blows
            ("boss.damageTimes", 0.6f, 1f),     // a blow takes 15-30, not 25-50
            ("pushFarther", 1f, 1.75f),         // its jump shoves 3.2 m, not 5.6
            ("boss.health.x", 75f, 100f),       // 75 to 92 health, not 100 to 126
            ("boss.health.y", 92f, 126f),
        };

        [MenuItem("Tools/429 Game/Enemies/First Big Spider: Easier")]
        public static void Easier() => Set(true);

        [MenuItem("Tools/429 Game/Enemies/First Big Spider: As Before")]
        public static void AsBefore() => Set(false);

        [MenuItem("Tools/429 Game/Enemies/First Big Spider: Easier", true)]
        [MenuItem("Tools/429 Game/Enemies/First Big Spider: As Before", true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        public static string Set(bool easier)
        {
            var notes = new List<string>();
            // What the bigger ones have now, before the one they're made from changes.
            var keep = new Dictionary<string, float[]>();
            foreach (var name in Bigger)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + name + ".prefab");
                var so = new SerializedObject(asset.GetComponent<SpiderBrain>());
                var values = new float[Numbers.Length];
                for (int i = 0; i < Numbers.Length; i++) values[i] = Get(Find(so, Numbers[i].path));
                keep[name] = values;
            }

            Change(Spider, so =>
            {
                foreach (var n in Numbers)
                {
                    var p = Find(so, n.path);
                    float to = easier ? n.easier : n.before;
                    notes.Add($"{Spider} {n.path}: {Get(p):0.##} -> {to:0.##}");
                    Put(p, to);
                }
            });
            foreach (var name in Bigger)
            {
                Change(name, so =>
                {
                    for (int i = 0; i < Numbers.Length; i++)
                    {
                        var p = Find(so, Numbers[i].path);
                        float now = easier ? Numbers[i].easier : Numbers[i].before;
                        // The same as the spider's own again: no need for a number of its own.
                        if (Mathf.Approximately(keep[name][i], now))
                        {
                            if (p.prefabOverride) PrefabUtility.RevertPropertyOverride(p, InteractionMode.AutomatedAction);
                        }
                        else Put(p, keep[name][i]);
                    }
                });
                notes.Add($"{name} keeps {string.Join(" / ", System.Array.ConvertAll(keep[name], v => v.ToString("0.##")))}");
            }
            string text = "[First Big Spider] " + (easier ? "Easier" : "As before") + "\n" + string.Join("\n", notes);
            Debug.Log(text);
            return text;
        }

        private static void Change(string name, System.Action<SerializedObject> change)
        {
            string path = Folder + name + ".prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var so = new SerializedObject(root.GetComponent<SpiderBrain>());
                change(so);
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // Health is in whole numbers, the rest isn't.
        private static float Get(SerializedProperty p) => p.propertyType == SerializedPropertyType.Integer ? p.intValue : p.floatValue;

        private static void Put(SerializedProperty p, float to)
        {
            if (p.propertyType == SerializedPropertyType.Integer) p.intValue = Mathf.RoundToInt(to);
            else p.floatValue = to;
        }

        // The number itself; the shove is its jump's.
        private static SerializedProperty Find(SerializedObject so, string path)
        {
            if (path.Contains(".")) return so.FindProperty(path);
            var attacks = so.FindProperty("attacks");
            for (int i = 0; i < attacks.arraySize; i++)
            {
                var move = attacks.GetArrayElementAtIndex(i);
                if (move.FindPropertyRelative("name").stringValue == Jump) return move.FindPropertyRelative(path);
            }
            throw new System.InvalidOperationException("[First Big Spider] no " + Jump + " attack on " + so.targetObject);
        }
    }
}
