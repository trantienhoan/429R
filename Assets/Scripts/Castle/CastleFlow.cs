using System.Collections.Generic;
using Game.Adventure;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Castle
{
    /// <summary>
    /// Lays the Connected Castle's two rooms over GAMESTAGES, in memory, after Adventure Flow has laid the shorter road: the scene
    /// and its FSM on disk stay as they are. With the switch off (Connected Castle.asset) nothing is laid, unless a run that began
    /// in the castle is loaded: a run keeps its road.
    /// Every new state looks at the run's road and lets a run on the old road through in the same frame.
    /// </summary>
    public class CastleFlow : MonoBehaviour
    {
        public const string StorageDoor = "Castle Door - Storage", BedroomDoor = "Castle Door - Bedroom", InBedroom = "Castle - Bedroom", Arrive = "Castle - Bedroom, Inside";

        public static CastleFlow Instance { get; private set; }
        public IReadOnlyList<string> Done => patch != null ? patch.Done : System.Array.Empty<string>();
        public IReadOnlyList<string> Problems => patch != null ? patch.Problems : System.Array.Empty<string>();
        public static bool Laid => Instance != null && Instance.patch != null;

        private FlowPatch patch;
        private PlayMakerFSM stages;
        private readonly List<FsmStateAction> walls = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Begin()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Make();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Make();

        private static void Make()
        {
            if (Instance != null || !CastleSettings.Allowed || FindAnyObjectByType<XROrigin>() == null) return;
            Instance = new GameObject("Castle Flow").AddComponent<CastleFlow>();
        }

        private void OnEnable() => AdventureRun.Reloaded += OnReloaded;
        private void OnDisable() => AdventureRun.Reloaded -= OnReloaded;

        private void Start()
        {
            CastleRun.NoteScene(gameObject.scene);
            if (CastleSettings.On) Lay();
        }

        // A run that began in the castle, with the switch off since: it goes on where it was.
        private void OnReloaded()
        {
            if (patch == null && CastleRun.OnCastle) Lay();
        }

        private void Lay()
        {
            stages = Game.GameStages.Fsm();
            if (stages == null || AdventureFlow.Instance == null)
            {
                Debug.LogError("[Castle] No GAMESTAGES, or the shorter Adventure is off: the castle isn't laid.");
                return;
            }
            patch = new FlowPatch(stages);
            var castle = FsmEvent.GetFsmEvent("castle");

            // The road, at the start of a run and where one goes on.
            patch.Add("Castle Or Road", "2 - The BR", new CastleRoadStop { begins = true });
            patch.Repoint("Clean Stage 1", "2 - The BR", "Castle Or Road");
            patch.Add("Castle Or Road, Again", "2 - The BR", new CastleRoadStop());
            patch.Repoint("CP Bedroom", "2 - The BR", "Castle Or Road, Again");
            patch.Append("BRM_COME", new CastleStand());

            // Storage: its door instead of the green path.
            // (Where it goes on to is laid with the Bedroom, below.)
            patch.Add(InBedroom, null, new CastleInBedroom(), new SetCheckpoint { checkpoint = "CP 2.5 - BR" });
            patch.Add(StorageDoor, InBedroom, new CastleDoorStop { room = RoomPlan.Storage, oldRoad = FsmEvent.GetFsmEvent("next") });
            patch.On(StorageDoor, "next", "Green Path - Storage");
            patch.Repoint("Mini Enemy", "Green Path - Storage", StorageDoor);
            patch.Add("Castle Storage?", "MiniBR_MagicTable", new CastleAsk { what = CastleAsk.What.StorageDone, castle = castle });
            patch.On("Castle Storage?", "castle", StorageDoor);
            patch.Repoint("Green Path Arrive - Start", "MiniBR_MagicTable", "Castle Storage?");
            patch.Append("MiniBR_MagicTable", new CastleHatTable());

            // The Bedroom.
            patch.Add(BedroomDoor, "Green Path - Bedroom", new CastleDoorStop { room = RoomPlan.Bedroom, oldRoad = FsmEvent.GetFsmEvent("next") });
            patch.On(BedroomDoor, "next", "Green Path - Bedroom");
            patch.Repoint("Enemy1 - Wait", "Green Path - Bedroom", BedroomDoor);
            // (The owner, 31 December: it's empty as the player comes in, then the runner head, then the hat table. The furniture
            // comes with the hat. The candy board waits at the open doors, not at the entrance.)
            patch.Add(Arrive, "Pumpkin_5", new CastleArrive());
            patch.Add("Castle Bedroom Done?", Arrive, new CastleAsk { what = CastleAsk.What.BedroomDone, castle = castle });
            patch.On("Castle Bedroom Done?", "castle", BedroomDoor);
            patch.On(InBedroom, "FINISHED", "Castle Bedroom Done?");
            patch.Append("BR_Magic_Table", new CastleHatTable());
            patch.Add("Castle Bedroom?", "2.5 - BR", new CastleAsk { what = CastleAsk.What.OnCastle, castle = castle });
            patch.On("Castle Bedroom?", "castle", InBedroom);
            patch.Repoint("CP 2.5 - BR", "2.5 - BR", "Castle Bedroom?");

            // What makes the walls come and go, and the light go out with them.
            foreach (string state in new[] { "BRM_COME", "Mini Enemy", "Enemy1 - Wait" })
                foreach (var action in stages.Fsm.GetState(state).Actions)
                    if (action.Enabled && (action is AnimatorPlay || action is ActivateGameObject { gameObject: { GameObject: { Name: "Bedroom_Light" } } }))
                        walls.Add(action);
            if (walls.Count != 5) patch.Problems.Add($"{walls.Count} wall and light actions found, not 5");
            Debug.Log($"[Castle] Laid over GAMESTAGES: {patch.Done.Count} changes in memory.");
            foreach (string p in patch.Problems) Debug.LogError("[Castle] Couldn't lay a part of the castle: " + p + ".");
        }

        /// <summary>The walls stand all the time in the castle, and the light stays on; on the old road they come and go.</summary>
        public static void WallsStay(bool stay)
        {
            if (Instance != null) foreach (var action in Instance.walls) action.Enabled = !stay;
        }
    }
}
