using System.Linq;
using HutongGames.PlayMaker;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Rooms > Livingroom Table: Stop Shaking (user 2026-12-03: "check why the table on the rooftop
    /// keep shaking"). Livingroom_Table was missed by the furniture clean-up: its Damage FSM "Wait for Collision" still
    /// ran a TweenScale and left on FINISHED to "Deal 1 damage" (a TweenPunch, a sound), which went straight back - a
    /// loop that shook it for ever. Like the other furniture (no jiggle, user rule): the TweenScale and TweenPunch go
    /// off and "Wait for Collision" keeps no FINISHED (EnemyHitDamage deals the damage; the global Damage still plays
    /// the smoke and sound). Re-runnable.
    /// </summary>
    public static class StopTableShakeMenu
    {
        private const string Path = "Assets/Prefabs/BedRoom/Livingroom_Table.prefab";

        [MenuItem("Tools/429 Game/Rooms/Livingroom Table: Stop Shaking")]
        public static void Apply()
        {
            var root = PrefabUtility.LoadPrefabContents(Path);
            int changes = 0;
            foreach (var fsm in root.GetComponents<PlayMakerFSM>())
            {
                if (fsm.FsmName != "Damage") continue;
                fsm.Fsm.Init(fsm);
                foreach (var state in fsm.FsmStates)
                {
                    state.LoadActions();
                    bool changed = false;
                    foreach (var action in state.Actions)
                    {
                        string type = action.GetType().Name;
                        bool tween = type == "TweenScale" || type == "TweenPunch";
                        if (!tween || !action.Enabled) continue;
                        if (state.Name != "Wait for Collision" && state.Name != "Deal 1 damage") continue;
                        action.Enabled = false;
                        changed = true;
                        changes++;
                    }
                    if (state.Name == "Wait for Collision" && state.Transitions.Any(t => t.EventName == "FINISHED"))
                    {
                        state.Transitions = state.Transitions.Where(t => t.EventName != "FINISHED").ToArray();
                        changes++;
                    }
                    if (changed) state.SaveActions();
                }
                EditorUtility.SetDirty(fsm);
            }
            if (changes > 0) PrefabUtility.SaveAsPrefabAsset(root, Path);
            PrefabUtility.UnloadPrefabContents(root);
            Debug.Log($"[Stop Table Shake] Livingroom_Table: {changes} change(s).");
        }

        [MenuItem("Tools/429 Game/Rooms/Livingroom Table: Stop Shaking", true)]
        private static bool CanApply() => !EditorApplication.isPlayingOrWillChangePlaymode;
    }
}
