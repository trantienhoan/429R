using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Adventure
{
    /// <summary>
    /// The old gate challenges have no way in any more (owner, 2026-12-25: "Remove all legacy gate challenges and their
    /// entrances. Do not relocate them."): the start rooftop's three roads to them (Stage 1 - The Start, next1-3 to Clean for
    /// Path 1-3) are taken out of GAMESTAGES as the scene loads, in memory. No switch brings them back. Their states, prefabs,
    /// records and achievements stay as they are, and so does the road to Storage (next).
    /// </summary>
    public static class RetiredGates
    {
        private const string From = "Stage 1 - The Start", To = "Clean for Path ";

        /// <summary>How many roads were closed in this scene (for tests).</summary>
        public static int Closed { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Closed = 0;
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Begin()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Close();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Close();

        private static void Close()
        {
            Closed = 0;
            if (Steam.DemoBuild.IsDemo) return;   // (there the circles lead to the demo's end, not to a gate)
            foreach (var fsm in Object.FindObjectsByType<PlayMakerFSM>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (fsm.FsmName != "GAMESTAGES") continue;
                var start = fsm.Fsm.GetState(From);
                if (start == null)
                {
                    Debug.LogError($"[Gates] GAMESTAGES has no '{From}': the old gate roads may still be open.");
                    return;
                }
                var stay = start.Transitions.Where(t => t.ToState == null || !t.ToState.StartsWith(To)).ToArray();
                Closed = start.Transitions.Length - stay.Length;
                start.Transitions = stay;
                return;
            }
        }
    }
}
