using System.Collections.Generic;
using Game.Combat;
using Game.Enemies;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Sets up the bug merge (user, 2026-12-04: "When there are too many of something, like spiders or cockroach or bees,
    /// make them merge into 1 ... a giant green one"; 2026-12-05: "5~10 spiders can merge into 1 big fat spider with extra
    /// health", as the first try's giants were mini bosses, four of them out of 20 spiders). Makes or updates:
    ///   - Spider_Fat, Cockroach_Fat, Bee_Fat: variants of Spider_Normal, Cockroach_Normal, Bee_Normal, so a normal bug's
    ///     bite, moves and Toughness (no boss hits, launches or specials), but big (size from how many merged: the Fats
    ///     table), slow, slower to bite, never dodging nor diving into a tree pumpkin, a fat belly (Fat Belly), the small
    ///     bugs' green pumpkin look, no
    ///     minions, no death flags, never the white bug, out at once (a quick pop from 35%), coming for the player, no
    ///     random size, 3 candies when beaten (as Spider_Giant). Their health and EXP are set by the merge (the merged
    ///     bugs' added up).
    ///   - Smoke_Flash_Small_Puff_Green, a green variant of the small puff (which stays white everywhere else).
    ///   - Resources/Bug Merge, the settings (the three kinds, the puff, the user's bubble_pop_1); numbers already in the
    ///     asset are kept.
    /// It moves the first try's Spider_Merged, Cockroach_Merged and Bee_Merged to the trash. Re-runnable.
    /// Tools > 429 Game > Enemies > Set Up Bug Merge.
    /// </summary>
    public static class BugMergeSetupMenu
    {
        private const string AssetPath = "Assets/Resources/" + BugMergeSettings.ResourceName + ".asset";
        private const string Folder = "Assets/Prefabs/Enemies/Enemies_Smarter/";
        private const string MaterialFolder = "Assets/Materials/";
        private const string PuffPath = "Assets/Prefabs/Effects/Smoke/Smoke_Flash_Small_Puff.prefab";
        private const string GreenPuffPath = "Assets/Prefabs/Effects/Smoke/Smoke_Flash_Small_Puff_Green.prefab";
        private const string SoundPath = "Assets/Audio/SFX/bubble_pop_1.wav";
        // Where the candies a fat bug drops come from.
        private const string CandiesFrom = "Spider_Giant";

        // The fat bug's name, the normal bug it's a variant of, its kind, and its size: from Min Group bugs to Max Group
        // (normal ones are 0.4-0.75 spider, 0.85-1.1 roach, 0.95-1.1 bee before their random size; the white mini bosses
        // 1.25-1.5, 1.9-2.2, 2.2-2.5).
        private static readonly (string name, string from, string kind, Vector2 size)[] Fats =
        {
            ("Spider_Fat", "Spider_Normal", "Spider", new Vector2(1.1f, 1.4f)),
            ("Cockroach_Fat", "Cockroach_Normal", "Cockroach", new Vector2(1.5f, 1.85f)),
            ("Bee_Fat", "Bee_Normal", "Bee", new Vector2(1.4f, 1.75f)),
        };

        // A normal bug, only fat: slow, slower to bite, warns longer, knocked back less, deeper sounds, never dodges.
        private const float FatSpeed = 0.7f;
        private const float FatRest = 1.3f;
        private const float FatWindUp = 1.2f;
        private const float FatKnockBack = 0.5f;
        private const float FatPitch = 0.75f;

        // The first try's merge giants (2026-12-04, variants of the giants: mini bosses), replaced by the fat bugs.
        private static readonly string[] OldGiants = { "Spider_Merged", "Cockroach_Merged", "Bee_Merged" };

        // Parts named like this are the mini bosses' gear (skull masks, crowns, pumpkins): off on the fat bugs.
        private static readonly string[] Gear = { "skull", "mask", "crown", "pumpkin" };

        private static readonly Color PuffDark = new(0.08f, 0.32f, 0.06f);
        private static readonly Color PuffLight = new(0.62f, 1f, 0.38f);

        [MenuItem("Tools/429 Game/Enemies/Set Up Bug Merge")]
        public static void SetUp()
        {
            Debug.Log(Apply());
        }

        /// <summary>Does it; returns what it did, for the Console.</summary>
        public static string Apply()
        {
            var log = new List<string>();
            var puff = GreenPuff(log);
            var made = new List<(string kind, GameObject fat)>();
            foreach (var f in Fats)
            {
                var fat = MakeFat(f.name, f.from, f.kind, f.size, log);
                if (fat != null) made.Add((f.kind, fat));
            }

            var settings = AssetDatabase.LoadAssetAtPath<BugMergeSettings>(AssetPath);
            bool newAsset = settings == null;
            if (newAsset)
            {
                if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
                settings = ScriptableObject.CreateInstance<BugMergeSettings>();
                AssetDatabase.CreateAsset(settings, AssetPath);
            }
            var so = new SerializedObject(settings);
            var kinds = so.FindProperty("kinds");
            kinds.arraySize = made.Count;
            for (int i = 0; i < made.Count; i++)
            {
                var entry = kinds.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("kind").stringValue = made[i].kind;
                entry.FindPropertyRelative("fat").objectReferenceValue = made[i].fat;
            }
            if (puff != null) so.FindProperty("puff").objectReferenceValue = puff;
            var sound = AssetDatabase.LoadAssetAtPath<AudioClip>(SoundPath);
            if (sound != null) so.FindProperty("sound").objectReferenceValue = sound;
            else log.Add("bubble_pop_1 is MISSING: no sound");
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();

            // The first try's giants go (only the settings pointed at them).
            foreach (var old in OldGiants)
            {
                string path = Folder + old + ".prefab";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) continue;
                log.Add(AssetDatabase.MoveAssetToTrash(path) ? $"{old} moved to the trash" : $"{old}: could NOT be moved to the trash");
            }

            log.Insert(0, $"[Bug Merge] {(newAsset ? "made" : "updated")} {AssetPath}: {made.Count} kinds, {settings.MinGroup}-{settings.MaxGroup} " +
                          $"merge into one fat bug when {settings.MinAlive}+ of a kind are about (within {settings.MaxSpread:0.#} m), " +
                          $"at most {settings.MaxFatAlive} fat one(s) of a kind, health x{settings.HealthTimes:0.##}, on {(settings.On ? "ON" : "OFF")}");
            return string.Join("\n", log);
        }

        private static GameObject MakeFat(string name, string from, string kind, Vector2 size, List<string> log)
        {
            string path = Folder + name + ".prefab";
            var basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + from + ".prefab");
            if (basePrefab == null)
            {
                log.Add($"{name}: {from} is MISSING, not made");
                return null;
            }
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            {
                var scene = EditorSceneManager.NewPreviewScene();
                try
                {
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab, scene);
                    instance.name = name;
                    PrefabUtility.SaveAsPrefabAsset(instance, path);
                    log.Add($"{name} made (a variant of {from})");
                }
                finally
                {
                    EditorSceneManager.ClosePreviewScene(scene);
                }
            }

            var green = AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + kind + "_Smol_Pumpkin_Green_Mat.mat");
            var candySource = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + CandiesFrom + ".prefab");
            var root = PrefabUtility.LoadPrefabContents(path);
            var notes = new List<string>();
            try
            {
                root.name = name;
                var brain = root.GetComponent<SpiderBrain>();
                if (brain == null)
                {
                    log.Add($"{name}: no Spider Brain, left as it is");
                    return null;
                }
                var so = new SerializedObject(brain);
                so.FindProperty("size").enumValueIndex = (int)SpiderBrain.SizeClass.Normal;
                so.FindProperty("randomSize").boolValue = false;
                so.FindProperty("anomalyChance").floatValue = 0f;
                so.FindProperty("noticeOnSpawn").boolValue = true;
                so.FindProperty("appearAnimation").stringValue = "";
                so.FindProperty("growFrom").floatValue = 0.35f;
                so.FindProperty("growSeconds").floatValue = 0.4f;
                so.FindProperty("minion").objectReferenceValue = null;
                so.FindProperty("setOnDeath").ClearArray();
                so.FindProperty("kamikazeChance").floatValue = 0f;
                // Too fat to dive into a tree pumpkin (the normal roach's way out, low on health).
                so.FindProperty("hideChance").floatValue = 0f;
                so.FindProperty("staysHigh").boolValue = false;
                so.FindProperty("special").enumValueIndex = (int)SpiderBrain.SpecialMove.None;
                var normal = so.FindProperty("normal");
                normal.FindPropertyRelative("scale").vector2Value = size;
                normal.FindPropertyRelative("speed").floatValue = FatSpeed;
                normal.FindPropertyRelative("rest").floatValue = FatRest;
                normal.FindPropertyRelative("windUp").floatValue = FatWindUp;
                normal.FindPropertyRelative("knockBack").floatValue = FatKnockBack;
                normal.FindPropertyRelative("pitch").floatValue = FatPitch;
                normal.FindPropertyRelative("dodgeChance").floatValue = 0f;
                so.ApplyModifiedPropertiesWithoutUndo();
                notes.Add($"size {size.x:0.##}-{size.y:0.##}, speed {FatSpeed}, bite as {from}");

                // A fat belly.
                if (root.GetComponent<FatBelly>() == null)
                {
                    root.AddComponent<FatBelly>();
                    notes.Add("fat belly added");
                }

                // The green pumpkin look on every part of its body.
                int swapped = 0;
                if (green != null)
                {
                    foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                    {
                        if (r is ParticleSystemRenderer) continue;
                        var mats = r.sharedMaterials;
                        bool changed = false;
                        for (int i = 0; i < mats.Length; i++)
                        {
                            if (mats[i] == null || mats[i] == green || !mats[i].name.StartsWith(kind + "_Smol")) continue;
                            mats[i] = green;
                            changed = true;
                            swapped++;
                        }
                        if (changed) r.sharedMaterials = mats;
                    }
                }
                else notes.Add($"{kind}_Smol_Pumpkin_Green_Mat MISSING");
                notes.Add($"{swapped} materials made green");

                // No mini boss gear.
                var off = new List<string>();
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (t == root.transform || !t.gameObject.activeSelf || !IsGear(t.name)) continue;
                    t.gameObject.SetActive(false);
                    off.Add(t.name);
                }
                if (off.Count > 0) notes.Add("gear off: " + string.Join(", ", off));

                // A few candies when it's beaten, like the giants.
                if (root.GetComponent<CandiesOnDeath>() == null && candySource != null &&
                    candySource.TryGetComponent(out CandiesOnDeath candies))
                {
                    var added = root.AddComponent<CandiesOnDeath>();
                    EditorUtility.CopySerialized(candies, added);
                    notes.Add($"candies on death (as {CandiesFrom})");
                }

                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            log.Add($"{name}: " + string.Join("; ", notes));
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        private static bool IsGear(string name)
        {
            foreach (var g in Gear)
            {
                if (name.IndexOf(g, System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
            }
            return false;
        }

        // The green merge puff: a variant of the white small puff, made once; its colours set every run.
        private static GameObject GreenPuff(List<string> log)
        {
            var white = AssetDatabase.LoadAssetAtPath<GameObject>(PuffPath);
            if (white == null)
            {
                log.Add("Smoke_Flash_Small_Puff is MISSING: no puff");
                return null;
            }
            if (AssetDatabase.LoadAssetAtPath<GameObject>(GreenPuffPath) == null)
            {
                var scene = EditorSceneManager.NewPreviewScene();
                try
                {
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(white, scene);
                    instance.name = "Smoke_Flash_Small_Puff_Green";
                    PrefabUtility.SaveAsPrefabAsset(instance, GreenPuffPath);
                    log.Add("Smoke_Flash_Small_Puff_Green made (a variant of Smoke_Flash_Small_Puff)");
                }
                finally
                {
                    EditorSceneManager.ClosePreviewScene(scene);
                }
            }
            var root = PrefabUtility.LoadPrefabContents(GreenPuffPath);
            var whiteSystems = white.GetComponentsInChildren<ParticleSystem>(true);
            int count = 0;
            try
            {
                // From the white puff's own colours (same systems in the same order), so a second run gives the same greens.
                var systems = root.GetComponentsInChildren<ParticleSystem>(true);
                for (int i = 0; i < systems.Length && i < whiteSystems.Length; i++)
                {
                    var main = systems[i].main;
                    main.startColor = Green(whiteSystems[i].main.startColor);
                    count++;
                }
                PrefabUtility.SaveAsPrefabAsset(root, GreenPuffPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            log.Add($"Smoke_Flash_Small_Puff_Green: start colours green on {count} particle systems");
            return AssetDatabase.LoadAssetAtPath<GameObject>(GreenPuffPath);
        }

        // Every colour of a start colour, whatever its mode, turned green by its brightness; alpha kept.
        private static ParticleSystem.MinMaxGradient Green(ParticleSystem.MinMaxGradient from)
        {
            var to = from;
            to.colorMin = Green(from.colorMin);
            to.colorMax = Green(from.colorMax);
            to.color = Green(from.color);
            if (from.gradientMin != null) to.gradientMin = Green(from.gradientMin);
            if (from.gradientMax != null) to.gradientMax = Green(from.gradientMax);
            if (from.gradient != null) to.gradient = Green(from.gradient);
            to.mode = from.mode;
            return to;
        }

        private static Gradient Green(Gradient from)
        {
            var keys = from.colorKeys;
            for (int i = 0; i < keys.Length; i++) keys[i].color = Green(keys[i].color);
            var to = new Gradient { mode = from.mode };
            to.SetKeys(keys, from.alphaKeys);
            return to;
        }

        private static Color Green(Color from)
        {
            float brightness = Mathf.Clamp01(from.r * 0.3f + from.g * 0.59f + from.b * 0.11f);
            var c = Color.Lerp(PuffDark, PuffLight, brightness);
            c.a = from.a;
            return c;
        }
    }
}
