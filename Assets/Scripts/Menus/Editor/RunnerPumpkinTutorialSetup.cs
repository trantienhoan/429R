using System.Linq;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Menu > Set Up Runner Pumpkin Tutorial (user 2026-12-03). When the start pumpkin breaks, Pumpkin_0
    /// (the first runner) jumps out of it. The moment it jumps up and shows its face to the player (user: "that's when the
    /// tut shows up"; it turns its face to them as it jumps out, then stands full size), the game pauses and a
    /// tutorial in two pages floats above it (the scene's Tutorial Notice, through Show Notice; once per save slot, like
    /// the start pumpkin's): the user's own words, in the tutorial titles' style (capitals, "!"). A trigger turns the page.
    /// It puts a small FSM "Tutorial" on Pumpkin_0.prefab: "Jump Out" (Runner Show Face: it turns its face to the player
    /// as it jumps, wherever they are; Show Notice after Jump Seconds) > "Done". Running it again rebuilds that FSM with
    /// the numbers below. Remove Runner Pumpkin Tutorial takes it off again.
    /// </summary>
    public static class RunnerPumpkinTutorialSetup
    {
        private const string PumpkinPath = "Assets/Prefabs/Items/Breakable/Pumpkin_0.prefab";
        private const string FsmName = "Tutorial";
        private const string OnceKey = "RunnerPumpkinTutorial";

        // The user's words (2026-12-03), only the case and the end changed to the tutorial titles' style ("THIS IS YOUR
        // ENEMY!"). Plain ASCII: the font atlas may not have other symbols.
        private static readonly string[] Titles =
        {
            "PUMPKIN LIKE THIS WILL TRY TO RUN AND HIDE, DO NOT LET THEM DO THAT!",
            "BREAK THEM OR BAD THING WILL HAPPEN!",
        };

        // Game seconds after it is made until the game stops. Measured 2026-12-03: it pops out at 1% size, hops ~1.3 m
        // (lands at 0.45 s, 23% grown) and is full size at 1.0 s (its Health FSM's Scale); turned to the player within
        // 0.2 s. So at 1.1 s it stands full size, facing the player. (Also the Show Notice action's Show After.)
        private const float JumpSeconds = 1.1f;
        // Seconds it keeps facing the player after the tutorial is closed, before it turns its back and hides.
        private const float FaceAfter = 0.6f;

        [MenuItem("Tools/429 Game/Menu/Set Up Runner Pumpkin Tutorial")]
        public static void SetUp()
        {
            if (OpenInPrefabMode()) return;
            var root = PrefabUtility.LoadPrefabContents(PumpkinPath);
            try
            {
                if (root.GetComponent<Game.PlayGround.RunAwayPumpkin>() == null)
                {
                    Debug.LogError("[Runner Pumpkin Tutorial] Pumpkin_0 has no Run Away Pumpkin. Nothing changed.");
                    return;
                }
                var component = root.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == FsmName);
                bool made = component == null;
                if (made)
                {
                    component = root.AddComponent<PlayMakerFSM>();
                    component.FsmName = FsmName;
                }
                var fsm = component.Fsm;
                fsm.Events = new[] { FsmEvent.Finished };

                var face = new RunnerShowFace();
                face.Reset();
                face.gameObject = new FsmOwnerDefault();
                face.afterSeconds = FaceAfter;

                var notice = new ShowNotice();
                notice.Reset();
                notice.titles = Titles.Select(t => new FsmString { Value = t }).ToArray();
                notice.bodies = Titles.Select(_ => new FsmString { Value = "" }).ToArray();
                notice.pictures = Titles.Select(_ => new FsmTexture()).ToArray();
                // Both pages float above Pumpkin_0 (the FSM's owner), the arrow pointing down at it.
                notice.above = new FsmOwnerDefault();
                notice.pagesAbove = Titles.Length;
                notice.showAfter = JumpSeconds;
                notice.onceKey = OnceKey;
                notice.oncePerInstall = true;
                notice.finishEvent = FsmEvent.Finished;

                var jump = new FsmState(fsm)
                {
                    Name = "Jump Out",
                    Position = new Rect(60f, 100f, 120f, 32f),
                    Actions = new FsmStateAction[] { face, notice },
                    Transitions = new[] { new FsmTransition { FsmEvent = FsmEvent.Finished, ToState = "Done" } },
                };
                var done = new FsmState(fsm)
                {
                    Name = "Done",
                    Position = new Rect(60f, 200f, 120f, 32f),
                    Actions = new FsmStateAction[0],
                    Transitions = new FsmTransition[0],
                };
                fsm.States = new[] { jump, done };
                fsm.StartState = jump.Name;
                foreach (var s in fsm.States) s.SaveActions();
                EditorUtility.SetDirty(component);
                PrefabUtility.SaveAsPrefabAsset(root, PumpkinPath);
                Debug.Log("[Runner Pumpkin Tutorial] Pumpkin_0: FSM 'Tutorial' " + (made ? "added" : "rebuilt") + ": as it jumps out " +
                          "it faces the player, and " + JumpSeconds + " s in the game stops for its 2 pages (once per save slot).");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [MenuItem("Tools/429 Game/Menu/Remove Runner Pumpkin Tutorial")]
        public static void Remove()
        {
            if (OpenInPrefabMode()) return;
            var root = PrefabUtility.LoadPrefabContents(PumpkinPath);
            try
            {
                var component = root.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == FsmName);
                if (component == null)
                {
                    Debug.Log("[Runner Pumpkin Tutorial] Pumpkin_0 has no 'Tutorial' FSM. Nothing changed.");
                    return;
                }
                Object.DestroyImmediate(component);
                PrefabUtility.SaveAsPrefabAsset(root, PumpkinPath);
                Debug.Log("[Runner Pumpkin Tutorial] Removed the 'Tutorial' FSM from Pumpkin_0.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [MenuItem("Tools/429 Game/Menu/Set Up Runner Pumpkin Tutorial", true)]
        [MenuItem("Tools/429 Game/Menu/Remove Runner Pumpkin Tutorial", true)]
        private static bool NotPlaying() => !EditorApplication.isPlaying;

        private static bool OpenInPrefabMode()
        {
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage == null || stage.assetPath != PumpkinPath) return false;
            Debug.LogError("[Runner Pumpkin Tutorial] Pumpkin_0 is open in Prefab Mode: close it first. Nothing changed.");
            return true;
        }
    }
}
