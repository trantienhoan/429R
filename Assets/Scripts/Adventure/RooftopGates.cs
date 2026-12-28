using System.Collections;
using UnityEngine;

namespace Game.Adventure
{
    /// <summary>
    /// The rooftop's tree fight after a win (plan/game/429-Hunt-Plan-Final.md, step 6, 2026-12-28): the same four stone gates
    /// open sooner, so the bugs come early and from more sides at once. Measured first: every bug of that fight goes for the
    /// tree already, a gate opened every 31 s, the first bite came after half a minute and the fourth gate never opened in
    /// time. Nothing else changes: the gates' own opening, the bugs, their number at once, the length of the fight, the tree's
    /// health, the giants and the boss. A first run is as ever. (Adventure Flow starts it; Hunt And War's Bigger switches it.)
    /// </summary>
    public class RooftopGates : MonoBehaviour
    {
        // The Info FSM guards the tree in this state; a gate's trigger waits in this one, and this event ends its wait.
        private const string Guard = "Roof_Start", Waiting = "Init", Open = "next";

        /// <summary>For tests: gates it opened, and when (seconds into the fight).</summary>
        public static int Opened { get; private set; }
        public static string Log { get; private set; } = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Opened = 0;
            Log = "";
        }

        /// <summary>The rooftop is there.</summary>
        public static void Begin()
        {
            Opened = 0;
            Log = "";
            if (HuntSettings.RoofGates == null) return;
            foreach (var old in FindObjectsByType<RooftopGates>(FindObjectsSortMode.None)) Destroy(old.gameObject);
            new GameObject("Rooftop Gates").AddComponent<RooftopGates>();
        }

        private IEnumerator Start()
        {
            var roof = Game.Gates.GateExit.Global("Rooftop_Base");
            PlayMakerFSM info = null;
            if (roof != null)
                foreach (var fsm in roof.GetComponents<PlayMakerFSM>()) if (fsm.FsmName == "Info") info = fsm;
            while (info != null && info.ActiveStateName != Guard) yield return null;
            var at = HuntSettings.RoofGates;
            if (info == null || at == null) { Destroy(gameObject); yield break; }

            float start = Time.time;
            for (int i = 0; i < 4; i++)
            {
                while (Time.time < start + at.Value[i] && info != null && info.ActiveStateName == Guard) yield return null;
                if (info == null || info.ActiveStateName != Guard) break;
                var gate = roof.transform.Find($"Gate.00{i}_Trigger");
                var fsm = gate != null && gate.gameObject.activeInHierarchy ? gate.GetComponent<PlayMakerFSM>() : null;
                if (fsm == null || fsm.ActiveStateName != Waiting) continue;
                fsm.SendEvent(Open);
                Opened++;
                Log += $"{i}@{Time.time - start:0} ";
            }
            Destroy(gameObject);
        }
    }
}
