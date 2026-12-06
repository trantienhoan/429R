using System.Collections.Generic;
using Game.Gates;
using Game.Weapons;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Game.Bowling.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Bowling > Set Up Fairy Ring (user PLAN 2026-11-27 item 1, the stand-and-fight in the Fairy's ring,
    /// put in gate 2 on 2026-12-05: after round 3's chest the ring lights on a corner of the dirt with a weapon rack; step
    /// in and spiders and roaches come up the lanes in waves; step out and it fades; then the giant pumpkin). Re-runnable,
    /// prefabs only (never the scene or GAMESTAGES):
    /// - Prefabs/Bowling/Fairy_Ring: Fairy Ring (its numbers and waves are set only when it's made: a re-run fills only
    ///   missing links, so hand changes stay) and its Rack: 3 Weapon Stands (frying pan, baseball bat, broom), placed only
    ///   when made.
    /// - Prefabs/Bowling/Bowling_Arena: its Bowling Stage's Fairy Ring is set to it (when empty).
    /// "Fairy Ring Off" empties that link again (the prefab stays).
    /// </summary>
    public static class FairyRingMenu
    {
        private const string Log = "[Fairy Ring]";
        private const string SetUpItem = "Tools/429 Game/Bowling/Set Up Fairy Ring";
        private const string OffItem = "Tools/429 Game/Bowling/Fairy Ring Off";
        private const string RingPath = "Assets/Prefabs/Bowling/Fairy_Ring.prefab";
        private const string ArenaPath = "Assets/Prefabs/Bowling/Bowling_Arena.prefab";
        private const string Bugs = "Assets/Prefabs/Enemies/Enemies_Smarter/";
        private const string PuffPath = "Assets/Prefabs/Effects/Smoke/Smoke_Flash_Small_Puff_Green.prefab";
        private const string DustPath = "Assets/Data/Effects/Green Path Line.mat";
        private const string LightSoundPath = "Assets/Audio/SFX/A_magical_glowing.wav";
        private const string WaveSoundPath = "Assets/Audio/SFX/creepy_angry_ghost_laugh.wav";
        private const string ClearSoundPath = "Assets/Audio/SFX/Clear,_resonant_bell_1.wav";
        // The rush moments' candies (Wave Rush): Candy_1, 2, 4, 5, 7, 8.
        private static readonly string[] CandyPaths =
        {
            "Assets/Prefabs/Items/Breakable/Candy_1.prefab", "Assets/Prefabs/Items/Breakable/Candy_2.prefab",
            "Assets/Prefabs/Items/Breakable/Candy_4.prefab", "Assets/Prefabs/Items/Breakable/Candy_5.prefab",
            "Assets/Prefabs/Items/Breakable/Candy_7.prefab", "Assets/Prefabs/Items/Breakable/Candy_8.prefab",
        };

        // The rack, in the ring's frame (z out, away from the dirt's middle: in front of a player stepping in): three
        // weapons upright in an arc 0.62 m from its middle, their grips at about 1 m (the broom's grip is high on it).
        private static readonly (string name, string path, Vector3 at)[] Rack =
        {
            ("Stand_Pan", "Assets/Prefabs/Weapon/Weapon_Frying_Pan.prefab", new Vector3(-0.44f, 0.85f, 0.44f)),
            ("Stand_Bat", "Assets/Prefabs/Weapon/Weapon_Baseball_Bat.prefab", new Vector3(0f, 0.85f, 0.62f)),
            ("Stand_Broom", "Assets/Prefabs/Weapon/Hammer_Broom.prefab", new Vector3(0.44f, 0.3f, 0.44f)),
        };

        [MenuItem(SetUpItem)]
        public static void SetUp()
        {
            var log = new List<string>();
            bool made = AssetDatabase.LoadAssetAtPath<GameObject>(RingPath) == null;
            if (made)
            {
                var fresh = new GameObject("Fairy_Ring");
                try
                {
                    fresh.AddComponent<FairyRing>();
                    PrefabUtility.SaveAsPrefabAsset(fresh, RingPath);
                }
                finally
                {
                    Object.DestroyImmediate(fresh);
                }
            }

            var root = PrefabUtility.LoadPrefabContents(RingPath);
            try
            {
                var ring = root.GetComponent<FairyRing>();
                if (ring == null) ring = root.AddComponent<FairyRing>();
                var so = new SerializedObject(ring);
                Link(so, "dustMaterial", AssetDatabase.LoadAssetAtPath<Material>(DustPath), log);
                Link(so, "puff", AssetDatabase.LoadAssetAtPath<GameObject>(PuffPath), log);
                Link(so, "lightSound", AssetDatabase.LoadAssetAtPath<AudioClip>(LightSoundPath), log);
                Link(so, "waveSound", AssetDatabase.LoadAssetAtPath<AudioClip>(WaveSoundPath), log);
                Link(so, "clearSound", AssetDatabase.LoadAssetAtPath<AudioClip>(ClearSoundPath), log);
                var candies = so.FindProperty("candies");
                if (candies.arraySize == 0)
                {
                    var found = new List<GameObject>();
                    foreach (var path in CandyPaths)
                    {
                        var candy = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                        if (candy != null) found.Add(candy);
                        else log.Add("no candy at " + path);
                    }
                    candies.arraySize = found.Count;
                    for (int i = 0; i < found.Count; i++) candies.GetArrayElementAtIndex(i).objectReferenceValue = found[i];
                }
                var waves = so.FindProperty("waves");
                if (waves.arraySize == 0)
                {
                    // Gate 2 has no bees (user 2026-11-08). 4 + 5 + 6 = 15 bugs.
                    SetWave(waves, 0, 4, 4, log, "Spider_Small", "Spider_Normal");
                    SetWave(waves, 1, 5, 4, log, "Spider_Normal", "Cockroach_Normal", "Spider_Normal");
                    SetWave(waves, 2, 6, 5, log, "Cockroach_Normal", "Spider_Normal");
                    log.Add("waves: 4 (small + normal spiders), 5 (spiders + roaches), 6 (roaches + spiders)");
                }
                so.ApplyModifiedPropertiesWithoutUndo();

                var rack = root.transform.Find("Rack");
                bool newRack = rack == null;
                if (newRack)
                {
                    rack = new GameObject("Rack").transform;
                    rack.SetParent(root.transform, false);
                }
                foreach (var (name, path, at) in Rack)
                {
                    var standObject = rack.Find(name);
                    if (standObject == null)
                    {
                        standObject = new GameObject(name).transform;
                        standObject.SetParent(rack, false);
                        standObject.localPosition = at;
                        // Facing the middle of the ring (the player).
                        var back = -new Vector3(at.x, 0f, at.z);
                        standObject.localRotation = back.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(back) : Quaternion.identity;
                        log.Add(name + " placed");
                    }
                    var stand = standObject.GetComponent<WeaponStand>();
                    if (stand == null) stand = standObject.gameObject.AddComponent<WeaponStand>();
                    var standSo = new SerializedObject(stand);
                    var weapon = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    var link = standSo.FindProperty("weapon");
                    if (link.objectReferenceValue == null)
                    {
                        if (weapon != null) link.objectReferenceValue = weapon.GetComponent<XRGrabInteractable>();
                        else log.Add("NO weapon at " + path);
                    }
                    var effect = standSo.FindProperty("appearEffect");
                    if (effect.objectReferenceValue == null) effect.objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(PuffPath);
                    standSo.ApplyModifiedPropertiesWithoutUndo();
                }
                PrefabUtility.SaveAsPrefabAsset(root, RingPath);
                log.Insert(0, made ? "Fairy_Ring made (" + RingPath + ")" : "Fairy_Ring kept (links checked)");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            // Gate 2: the arena's Bowling Stage brings it (only its one link is touched: the arena is set up by hand).
            var arena = AssetDatabase.LoadAssetAtPath<GameObject>(ArenaPath);
            var stage = arena != null ? arena.GetComponentInChildren<BowlingStage>(true) : null;
            var ringAsset = AssetDatabase.LoadAssetAtPath<GameObject>(RingPath);
            if (stage == null) log.Add("NO Bowling Stage in " + ArenaPath + ": not linked");
            else
            {
                var stageSo = new SerializedObject(stage);
                var link = stageSo.FindProperty("fairyRing");
                if (link.objectReferenceValue == null)
                {
                    link.objectReferenceValue = ringAsset.GetComponent<FairyRing>();
                    stageSo.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(stage);
                    log.Add("Bowling_Arena: Fairy Ring linked (gate 2: after round 3's chest, before the giant pumpkin)");
                }
                else log.Add("Bowling_Arena: Fairy Ring already linked");
            }
            AssetDatabase.SaveAssets();
            Debug.Log(Log + " Set up (prefabs only; no scene save needed):\n- " + string.Join("\n- ", log));
        }

        [MenuItem(OffItem)]
        public static void Off()
        {
            var arena = AssetDatabase.LoadAssetAtPath<GameObject>(ArenaPath);
            var stage = arena != null ? arena.GetComponentInChildren<BowlingStage>(true) : null;
            if (stage == null)
            {
                Debug.LogWarning(Log + " No Bowling Stage in " + ArenaPath + ": nothing changed.");
                return;
            }
            var so = new SerializedObject(stage);
            var link = so.FindProperty("fairyRing");
            if (link.objectReferenceValue == null)
            {
                Debug.Log(Log + " Off: it wasn't linked (gate 2 goes straight to the giant pumpkin).");
                return;
            }
            link.objectReferenceValue = null;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(stage);
            AssetDatabase.SaveAssets();
            Debug.Log(Log + " Off: gate 2 goes straight to the giant pumpkin again (Fairy_Ring prefab kept).");
        }

        [MenuItem(SetUpItem, true)]
        [MenuItem(OffItem, true)]
        private static bool NotPlaying() => !EditorApplication.isPlaying;

        private static void Link(SerializedObject so, string field, Object value, List<string> log)
        {
            var p = so.FindProperty(field);
            if (p == null || p.objectReferenceValue != null) return;
            if (value == null)
            {
                log.Add("nothing found for " + field);
                return;
            }
            p.objectReferenceValue = value;
        }

        private static void SetWave(SerializedProperty waves, int index, int count, int mostAlive, List<string> log, params string[] bugNames)
        {
            if (waves.arraySize <= index) waves.arraySize = index + 1;
            var wave = waves.GetArrayElementAtIndex(index);
            wave.FindPropertyRelative("count").intValue = count;
            wave.FindPropertyRelative("mostAlive").intValue = mostAlive;
            var bugs = wave.FindPropertyRelative("bugs");
            var found = new List<GameObject>();
            foreach (var bugName in bugNames)
            {
                var bug = AssetDatabase.LoadAssetAtPath<GameObject>(Bugs + bugName + ".prefab");
                if (bug != null) found.Add(bug);
                else log.Add("NO bug " + bugName);
            }
            bugs.arraySize = found.Count;
            for (int i = 0; i < found.Count; i++) bugs.GetArrayElementAtIndex(i).objectReferenceValue = found[i];
        }
    }
}
