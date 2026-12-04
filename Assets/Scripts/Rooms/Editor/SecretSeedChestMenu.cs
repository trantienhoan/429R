using System.Collections.Generic;
using System.Linq;
using Game.Rooms;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Rooms > Set Up Secret Room Seed Chest (user, 2026-12-04: "add a chest that gives a piece of a
    /// seed in secret room, with a chance"). Re-runnable; it changes prefabs only (no scene). It makes:
    /// - Prefabs/Items/Chest/Seed_Secret: a copy of the whack round's seed (Seed_Whack). Taken, it does what a room's
    ///   seed does (heals: Health1 + 6 candies' worth, +1 "A piece of the Seed", its green smoke and a voice line) with
    ///   the GAMESTAGES parts unticked: it sets no room bool (The_Seed / *_Gear) and sends no event, so the room's flow
    ///   doesn't move on.
    /// - Prefabs/Items/Chest/Treasure_Chest_and_Seed_Secret: a copy of Treasure_Chest_and_Seed_Whack whose Seed_Pos
    ///   makes Seed_Secret.
    /// - The two secret rooms (Bedroom_Kit_Base, Livingroom_Kit_Base): their Secret Room's Seed Chest = that chest.
    /// The chance is the Secret Room's Seed Chest Chance (0.25 at first).
    /// </summary>
    public static class SecretSeedChestMenu
    {
        private const string Dir = "Assets/Prefabs/Items/Chest/";
        public const string SeedPath = Dir + "Seed_Secret.prefab";
        public const string ChestPath = Dir + "Treasure_Chest_and_Seed_Secret.prefab";
        private static readonly string[] RoomPaths =
        {
            "Assets/Prefabs/Bases/Bedroom_Kit_Base.prefab",
            "Assets/Prefabs/Bases/Livingroom_Kit_Base.prefab",
        };

        [MenuItem("Tools/429 Game/Rooms/Set Up Secret Room Seed Chest")]
        public static void SetUp()
        {
            var notes = new List<string>();
            if (!MakeSeed(notes) || !MakeChest(notes))
            {
                Debug.LogError("[Secret Seed Chest] " + string.Join(" | ", notes));
                return;
            }
            var chest = AssetDatabase.LoadAssetAtPath<GameObject>(ChestPath);
            foreach (var path in RoomPaths) WireRoom(path, chest, notes);
            AssetDatabase.SaveAssets();
            Debug.Log("[Secret Seed Chest] " + string.Join(" | ", notes));
        }

        // The piece: Seed_Whack's copy with every GAMESTAGES action unticked (Set Fsm Variable on GAMESTAGES, and the
        // Send Event "Damage" to the lid's Info FSM). Healing, the item and the story smoke stay.
        private static bool MakeSeed(List<string> notes)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(SeedPath) == null &&
                !AssetDatabase.CopyAsset(Dir + "Seed_Whack.prefab", SeedPath))
            {
                notes.Add("couldn't copy Seed_Whack");
                return false;
            }
            var root = PrefabUtility.LoadPrefabContents(SeedPath);
            try
            {
                var fsm = root.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Rotate and Wait");
                if (fsm == null)
                {
                    notes.Add("Seed_Secret has no 'Rotate and Wait' FSM");
                    return false;
                }
                fsm.Fsm.Init(fsm);
                int off = 0;
                foreach (var state in fsm.Fsm.States)
                {
                    if (state.Name != "Activate Stuffs" && state.Name != "not get picked") continue;
                    state.LoadActions();
                    bool changed = false;
                    foreach (var action in state.Actions)
                    {
                        bool flow = action is SetFsmVariable set && set.fsmName != null && set.fsmName.Value == "GAMESTAGES" ||
                                    action is SendEvent send && send.sendEvent != null && send.sendEvent.Name == "Damage";
                        if (!flow || !action.Enabled) continue;
                        action.Enabled = false;
                        changed = true;
                        off++;
                    }
                    if (changed) state.SaveActions();
                }
                EditorUtility.SetDirty(fsm);
                PrefabUtility.SaveAsPrefabAsset(root, SeedPath);
                notes.Add($"Seed_Secret: {off} GAMESTAGES action(s) unticked");
                return true;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // The chest: Treasure_Chest_and_Seed_Whack's copy, its Seed_Pos making Seed_Secret.
        private static bool MakeChest(List<string> notes)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(ChestPath) == null &&
                !AssetDatabase.CopyAsset(Dir + "Treasure_Chest_and_Seed_Whack.prefab", ChestPath))
            {
                notes.Add("couldn't copy Treasure_Chest_and_Seed_Whack");
                return false;
            }
            var seed = AssetDatabase.LoadAssetAtPath<GameObject>(SeedPath);
            var root = PrefabUtility.LoadPrefabContents(ChestPath);
            try
            {
                var pos = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Seed_Pos");
                var fsm = pos != null ? pos.GetComponent<PlayMakerFSM>() : null;
                if (fsm == null)
                {
                    notes.Add("the chest has no Seed_Pos FSM");
                    return false;
                }
                fsm.Fsm.Init(fsm);
                bool done = false;
                foreach (var state in fsm.Fsm.States)
                {
                    state.LoadActions();
                    bool changed = false;
                    foreach (var action in state.Actions)
                    {
                        if (action is not CreateObject create) continue;
                        create.gameObject = new FsmGameObject { Value = seed };
                        changed = done = true;
                    }
                    if (changed) state.SaveActions();
                }
                if (!done)
                {
                    notes.Add("the chest's Seed_Pos has no Create Object");
                    return false;
                }
                EditorUtility.SetDirty(fsm);
                PrefabUtility.SaveAsPrefabAsset(root, ChestPath);
                notes.Add("Treasure_Chest_and_Seed_Secret makes Seed_Secret");
                return true;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // A secret room's Seed Chest (only that field; the room prefab is left as it is otherwise).
        private static void WireRoom(string path, GameObject chest, List<string> notes)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var room = asset != null ? asset.GetComponentInChildren<SecretRoom>(true) : null;
            if (room == null)
            {
                notes.Add($"no Secret Room in {path}");
                return;
            }
            var so = new SerializedObject(room);
            so.FindProperty("seedChest").objectReferenceValue = chest;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(room);
            PrefabUtility.SavePrefabAsset(asset);
            notes.Add($"{asset.name}: Seed Chest set");
        }
    }
}
