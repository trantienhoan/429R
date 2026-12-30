using System.Collections;
using System.Collections.Generic;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Adventure
{
    /// <summary>
    /// Lays the shorter Adventure's road over GAMESTAGES as the game scene loads (docs/429-Adventure-and-Gates.md), in memory
    /// only: the scene keeps its original states and transitions, so Adventure Settings' switch (or Off for one part) is the
    /// whole rollback. It makes itself, like Dreamland's session.
    /// P0:
    ///   Rooftop_ON, Rooftop_ON PG -> Rooftop Rest -> Damage The Lid          (was Prepare_Whack_6 ... Whack 7)
    ///   Bonus Round BR -> Rest Stop -> Demo?                                  (was Demo?)
    ///   CP LivingRoom -> Bonus Left BR -> (waiting) Bonus Round BR / 3 - LivingRoom
    ///   CP Rooftop -> Bonus Left PR -> (waiting) Bonus Round PR / Rooftop_ON
    /// The states of the barrel fights stay in the FSM, reached by nothing (a developer can still jump there).
    /// P2:
    ///   a hat's smoke -> Run (the room's state) -> Boss Escape, or the room's state itself when it's as it always was
    ///   Green Path Arrive - Storage -> Magic Candy 1 -> Pumpkin_5; Demo? (and a resume) -> Magic Candy 2 -> 3 - LivingRoom;
    ///   Bonus Round LR -> Magic Candy 3 -> Pumpkin_7
    /// </summary>
    [DisallowMultipleComponent]
    public class AdventureFlow : MonoBehaviour
    {
        public const string RooftopState = "Rooftop Rest";
        public const string RestState = "Rest Stop";
        private const string TreeState = "Wait For the Punch";
        private const string TreeGuard = "Roof_Start";
        public const string TowerKey = RestBoard.WithBonus;
        public const string SparringKey = "bonus.sparring";
        public const string WhackKey = "bonus.whack";

        public static AdventureFlow Instance { get; private set; }

        /// <summary>What was changed, and what couldn't be (for the menu's Check and tests).</summary>
        public IReadOnlyList<string> Done => patch != null ? patch.Done : System.Array.Empty<string>();
        public IReadOnlyList<string> Problems => patch != null ? patch.Problems : new[] { "GAMESTAGES wasn't found" };

        private FlowPatch patch;
        private PlayMakerFSM stages;
        private string state = "";
        private float payAt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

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
            if (Instance != null || !AdventureSettings.On || FindAnyObjectByType<XROrigin>() == null) return;
            new GameObject("Adventure Flow").AddComponent<AdventureFlow>();
        }

        private void Awake()
        {
            Instance = this;
            foreach (var fsm in FindObjectsByType<PlayMakerFSM>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (fsm.FsmName == "GAMESTAGES") stages = fsm;
            if (stages == null)
            {
                Debug.LogError("[Adventure] No GAMESTAGES in this scene: the original flow.");
                return;
            }
            patch = new FlowPatch(stages);
            Lay(AdventureSettings.I);
            RewardShow.Begin(gameObject);
            Debug.Log($"[Adventure] The shorter road is laid: {patch.Done.Count} changes in memory.");
            foreach (string p in patch.Problems) Debug.LogError("[Adventure] Couldn't lay a part of the road: " + p + ".");
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Lay(AdventureSettings set)
        {
            if (set.rooftop.quiet)
            {
                patch.Add(RooftopState, "Damage The Lid", At("CP Rooftop"), new RooftopRestStop());
                patch.Repoint("Rooftop_ON", "Prepare_Whack_6", RooftopState);
                patch.Repoint("Rooftop_ON PG", "Prepare_Whack_6", RooftopState);
            }
            if (set.rest.on)
            {
                patch.Add(RestState, "Demo?", new RestStop());
                patch.Repoint("Bonus Round BR", "Demo?", RestState);
            }
            if (set.offers.on)
            {
                Waiting("Bonus Left BR", "CP LivingRoom", "3 - LivingRoom", "Bonus Round BR", TowerKey, "Bedroom_Base_Pos", "Bedroom_Base", "Bedroom_GO", 1f);
                Waiting("Bonus Left PR", "CP Rooftop", "Rooftop_ON", "Bonus Round PR", WhackKey, "Livingroom_Base_Pos", "Livingroom_Base", "GO4", 1.5f);
            }
            if (set.rooms.variants && set.rooms.list.Length > 0)
            {
                RoomSets.Begin(stages);
                Variants(RoomPlan.Storage, "--MiniBedroom--", "-EnemyManager 0", "Pumpkin_1", "Boss Escape Mini",
                    ("Smoke Wait", "Mini Stuffs"), ("Smoke Wait 3", "Mini Stuffs Chaos"), ("Smoke P Wait", "Mini Pumpkins"));
                Variants(RoomPlan.Bedroom, "--Bedroom--", "-EnemyManager 1", "Pumpkin_2", "Boss Escape BR",
                    ("Smoke Wait 2", "BR_Stuffs"), ("SmokeC Wait", "BR_Chaos"), ("SmokeP Wait 2", "BR_Pumpkins"));
                Variants(RoomPlan.Living, "--Livingroom--", "-EnemyManager 2", "Pumpkin_4", "Boss Escape LR",
                    ("Smoke S Wait", "LR - Stuffs"), ("Smoke C Wait", "LR - Chaos"));
                Variants(RoomPlan.Playroom, "--Livingroom_Jenga--", "-EnemyManager 3", "Pumpkin_6", "Boss Escape Jenga",
                    ("Smoke Stuffs", "Jenga Tower"), ("Smoke Chaos", "Jenga Tower 2"));
            }
            if (set.powers.on && set.powers.list.Length > 0)
            {
                RunPowers.Begin(gameObject);
                CandyFinds.Begin(gameObject);
                Candy(1, "Pumpkin_5", "Green Path Arrive - Storage");
                Candy(2, "3 - LivingRoom", "Demo?", set.offers.on ? "Bonus Left BR" : "CP LivingRoom");
                Candy(3, "Pumpkin_7", "Bonus Round LR");
            }
        }

        // Between a checkpoint and its next state: the bonus round the player earned and never answered, if there's one.
        private void Waiting(string name, string after, string next, string bonus, string key, string roomPoint, string roomGlobal, string wallsDown, float scale)
        {
            patch.Add(name, next, new BonusStillWaits
            {
                key = key, roomPoint = roomPoint, roomGlobal = roomGlobal, wallsDown = wallsDown, scale = scale, pending = FsmEvent.GetFsmEvent("next"),
            });
            patch.On(name, "next", bonus);
            patch.Repoint(after, next, name);
        }

        // Between a hat's smoke and the room's state: this run's variant. The room's own state is still where it goes when
        // that's the variant.
        private void Variants(string room, string holder, string manager, string pumpkin, string after, params (string smoke, string classic)[] ways)
        {
            foreach (var (smoke, classic) in ways)
            {
                string name = "Run " + classic;
                patch.Add(name, after, new RoomVariantStop
                {
                    room = room, holder = holder, manager = manager, pumpkinBool = pumpkin, classic = FsmEvent.GetFsmEvent("next"),
                });
                patch.On(name, "next", classic);
                patch.Repoint(smoke, classic, name);
            }
        }

        private void Candy(int after, string next, params string[] from)
        {
            string name = "Magic Candy " + after;
            patch.Add(name, next, new CandyStop { after = after });
            foreach (string f in from) patch.Repoint(f, next, name);
        }

        private static SetCheckpoint At(string checkpoint) => new() { checkpoint = checkpoint };

        // The run's route and room, noted as the stages go by.
        private void Update()
        {
            if (stages == null) return;
            // (A reward that couldn't go into the pocket as it was won.)
            if (AdventureRun.OwesAny && Time.unscaledTime >= payAt)
            {
                payAt = Time.unscaledTime + 2f;
                if (Game.Saving.Checkpoints.HasResumed && !Game.Saving.Checkpoints.IsDying) WrapPay.PayOwed("tried again");
            }
            string now = stages.ActiveStateName ?? "";
            if (now == state) return;
            string before = state;
            state = now;
            GreenSigns.Passed(before, now);
            switch (now)
            {
                case "2 - The BR": AdventureRun.SetRoute("main"); AdventureRun.SetRoom("Storage"); break;
                case "2.5 - BR": AdventureRun.SetRoom("Bedroom"); break;
                case "3 - LivingRoom": AdventureRun.SetRoom("Living Room"); break;
                case "Scale LR": AdventureRun.SetRoom("Playroom"); break;
                case "Path 1 ON": AdventureRun.SetRoute("gate1"); GateEnd.Started(); break;
                case "Path 2 ON": AdventureRun.SetRoute("gate2"); GateEnd.Started(); break;
                case "Path 3 ON": AdventureRun.SetRoute("gate3"); GateEnd.Started(); break;
                case RooftopState: AdventureRun.SetRoom("Rooftop"); break;
                case "BR_Magic_Table": Hats(RoomPlan.Bedroom); break;
                case "Magic_Table": Hats(RoomPlan.Living); break;
                // (Each room's fight ends here only by its seed piece being taken.)
                case "Green Path - Storage": Won(RoomPlan.Storage, before == "Mini Enemy"); break;
                case "Green Path - Bedroom": Won(RoomPlan.Bedroom, before == "Enemy1 - Wait"); break;
                case "Green Path - Living Room": Won(RoomPlan.Living, before == "Enemy2 - Wait"); break;
                case "Green Path - Playroom": Won(RoomPlan.Playroom, before == "Enemy 3 Stuffs"); break;
                case "Clean Mini":
                case "Clean Enemy 1":
                case "Clean Enemy 2":
                case "Clean Enemy 3":
                    if (RoomSets.Instance != null) RoomSets.Instance.Cleared();
                    break;
                case TreeState:
                    TreeEcho.Begin();
                    RooftopGates.Begin();
                    HutongGames.PlayMaker.Actions.GiantSmash.NewFight();
                    LastGarden.Begin();
                    LastGift.Begin();
                    if (AdventureSettings.I.rooftop.quiet && AdventureSettings.I.rooftop.treeSeconds > 0f) StartCoroutine(TreeTime(AdventureSettings.I.rooftop.treeSeconds));
                    break;
            }
        }

        private static void Hats(string room)
        {
            if (RoomSets.Instance != null && AdventureSettings.I.rooms.twoHats) HatOffer.Begin(room);
        }

        private static void Won(string room, bool fought)
        {
            if (fought) CandyFinds.RoomDone(room);
            if (RoomSets.Instance != null) RoomSets.Instance.RoomWon(room, fought);
        }

        // The rooftop's own FSM guards the tree until its song ends (or the tree is dead); here its song fades out sooner, and
        // the same event goes on to the boss. Nothing is skipped: Call Boss, the giant and BOSSPUNCH come as ever.
        private IEnumerator TreeTime(float seconds)
        {
            var roof = Game.Gates.GateExit.Global("Rooftop_Base");
            PlayMakerFSM info = null;
            if (roof != null)
                foreach (var fsm in roof.GetComponents<PlayMakerFSM>()) if (fsm.FsmName == "Info") info = fsm;
            if (info == null) yield break;
            while (info != null && stages.ActiveStateName == TreeState && info.ActiveStateName != TreeGuard) yield return null;
            const float fade = 3f;
            float left = seconds - fade;
            while (left > 0f && Guarding(info)) { left -= Time.deltaTime; yield return null; }
            if (!Guarding(info)) yield break;
            info.TryGetComponent(out AudioSource song);
            float volume = song != null ? song.volume : 1f;
            for (float t = 0f; t < fade && Guarding(info); t += Time.deltaTime)
            {
                if (song != null) song.volume = volume * (1f - t / fade);
                yield return null;
            }
            bool still = Guarding(info);
            if (song != null)
            {
                if (still) song.Stop();
                song.volume = volume;
            }
            if (still) info.SendEvent("FINISHED");
        }

        private bool Guarding(PlayMakerFSM info) => info != null && info.ActiveStateName == TreeGuard && stages.ActiveStateName == TreeState;
    }
}
