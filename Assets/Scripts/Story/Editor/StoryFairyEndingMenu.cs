using System.Collections.Generic;
using System.Linq;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Story > Ending: Fairy Brings The Chest (user 2026-11-30: "after the boss Dies, few seconds after
    /// that, the Green fairy comes, congrats us, say few words, then goes away leave behind the chest, Player hit the
    /// chest, pick up the seed and restart the game"; the chest came too soon and on top of the Fairy). GAMESTAGES:
    /// - "wait" (the boss's death): its Fairy_Pos (the Fairy in the middle of the arena, with the start rooftop's candles
    ///   and Knight) and its touch-the-Fairy Trigger Event are switched off; a Story Ending action is added (the Fairy
    ///   comes to the player, cheers, talks, leaves the chest; the seed taken sets GAMEOVER behind a black fade);
    ///   FINISHED goes straight to "Thank For Playing" (was "fairy reward").
    /// - "Thank For Playing": its Fairy_Good_Light off and its --EndGame-Reward-- chest (the old one, at the middle) are
    ///   switched off; it still remembers the boss beaten and waits for GAMEOVER.
    /// Scene only (save it afterwards). Running it again changes nothing; "Back As Before" undoes it.
    /// </summary>
    public static class StoryFairyEndingMenu
    {
        private const string Log = "[Story Ending]";
        private const string WaitState = "wait";
        private const string RewardState = "fairy reward";
        private const string ThanksState = "Thank For Playing";
        private const string FairyPrefab = "Assets/Prefabs/Player/Fairy.prefab";
        private const string ChestPrefab = "Assets/Prefabs/Items/Chest/Treasure_Chest_GAMEOVER.prefab";
        private const string RestartVariable = "LevelREStartPos";

        [MenuItem("Tools/429 Game/Story/Ending: Fairy Brings The Chest")]
        public static void SetUp() => Debug.Log(Apply(true));

        [MenuItem("Tools/429 Game/Story/Ending: Back As Before")]
        public static void BackAsBefore() => Debug.Log(Apply(false));

        [MenuItem("Tools/429 Game/Story/Ending: Fairy Brings The Chest", true)]
        [MenuItem("Tools/429 Game/Story/Ending: Back As Before", true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        public static string Apply(bool on)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return $"{Log} Stop play mode first; nothing changed.";
            var gs = Resources.FindObjectsOfTypeAll<PlayMakerFSM>()
                .FirstOrDefault(x => x.FsmName == "GAMESTAGES" && x.gameObject.scene.IsValid() && !EditorUtility.IsPersistent(x));
            if (gs == null) return $"{Log} No GAMESTAGES FSM in the open scene (open 2 Game Scene); nothing changed.";
            if (!gs.Fsm.Initialized) gs.Fsm.Init(gs);
            var f = gs.Fsm;
            var wait = Loaded(f, WaitState);
            var thanks = Loaded(f, ThanksState);
            if (wait == null || thanks == null || f.GetState(RewardState) == null)
                return $"{Log} GAMESTAGES is missing '{WaitState}', '{ThanksState}' or '{RewardState}' (or an action couldn't be read); nothing changed.";
            var fairy = AssetDatabase.LoadAssetAtPath<GameObject>(FairyPrefab);
            var chest = AssetDatabase.LoadAssetAtPath<GameObject>(ChestPrefab);
            if (on && (fairy == null || chest == null)) return $"{Log} Missing {FairyPrefab} or {ChestPrefab}; nothing changed.";

            Undo.RecordObject(gs, on ? "Ending: Fairy Brings The Chest" : "Ending: Back As Before");
            var changes = new List<string>();
            var changed = new HashSet<FsmState>();

            foreach (var action in wait.Actions)
            {
                bool target = action is ActivateGameObject a && Target(a) == "Fairy_Pos" || action is TriggerEvent;
                if (!target || action.Enabled == !on) continue;
                action.Enabled = !on;
                changed.Add(wait);
                changes.Add($"'{WaitState}' {Name(action)} {(on ? "off" : "on")}");
            }
            foreach (var action in thanks.Actions)
            {
                bool target = action is ActivateGameObject a && (Target(a) == "$Fairy_Good_Light" || Target(a).StartsWith("--EndGame-Reward--"));
                if (!target || action.Enabled == !on) continue;
                action.Enabled = !on;
                changed.Add(thanks);
                changes.Add($"'{ThanksState}' {Name(action)} {(on ? "off" : "on")}");
            }

            var ending = wait.Actions.OfType<StoryEndingBegin>().FirstOrDefault();
            if (on && ending == null)
            {
                ending = new StoryEndingBegin();
                ending.Reset();
                ending.fairy = new FsmGameObject { Value = fairy };
                ending.chest = new FsmGameObject { Value = chest };
                var restart = gs.FsmVariables.FindFsmVector3(RestartVariable) ?? FsmVariables.GlobalVariables.FindFsmVector3(RestartVariable);
                if (restart != null) ending.restartAt = restart;
                wait.Actions = wait.Actions.Append(ending).ToArray();
                changed.Add(wait);
                changes.Add($"'{WaitState}' + Story Ending (restart at {(restart != null ? "$" + RestartVariable : "(-0.01, 0, -10.9)")})");
            }
            else if (!on && ending != null)
            {
                wait.Actions = wait.Actions.Where(x => !(x is StoryEndingBegin)).ToArray();
                changed.Add(wait);
                changes.Add($"'{WaitState}' Story Ending removed");
            }

            var finished = wait.Transitions.FirstOrDefault(t => t.EventName == "FINISHED");
            string to = on ? ThanksState : RewardState;
            if (finished != null && finished.ToState != to)
            {
                changes.Add($"'{WaitState}' FINISHED -> '{to}' (was '{finished.ToState}')");
                finished.ToState = to;
            }

            if (changes.Count == 0) return $"{Log} Already {(on ? "set: the Fairy brings the chest" : "as before")}; nothing changed.";
            foreach (var s in changed) s.SaveActions();
            EditorUtility.SetDirty(gs);
            EditorSceneManager.MarkSceneDirty(gs.gameObject.scene);
            return $"{Log} {string.Join("; ", changes)}. SAVE THE SCENE.";
        }

        private static string Target(ActivateGameObject a)
        {
            var go = a.gameObject != null ? a.gameObject.GameObject : null;
            if (go == null) return "";
            if (go.UseVariable) return "$" + go.Name;
            return go.Value != null ? go.Value.name : "";
        }

        private static string Name(FsmStateAction action) =>
            action is ActivateGameObject a ? $"Activate {Target(a)}" : action.GetType().Name;

        // The state with its actions loaded, or null if it's missing or an action couldn't be read (saving would drop it).
        private static FsmState Loaded(Fsm f, string name)
        {
            var state = f.GetState(name);
            if (state == null) return null;
            state.LoadActions();
            return state.ActionData.ActionCount == state.Actions.Length ? state : null;
        }
    }
}
