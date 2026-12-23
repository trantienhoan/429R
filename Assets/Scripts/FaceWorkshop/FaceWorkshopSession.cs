using Game.Dreamland;
using Game.Menus;
using Game.Saving;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.FaceWorkshop
{
    /// <summary>
    /// Puts the painting booth on the start rooftop while it's quiet, takes it away when the game moves on, and starts the
    /// fight (docs/429-Face-Workshop.md). Makes itself when the game scene loads: nothing of it is saved in the scene, and
    /// with the settings' Availability on Off it isn't there at all.
    /// </summary>
    [DisallowMultipleComponent]
    public class FaceWorkshopSession : MonoBehaviour
    {
        public static FaceWorkshopSession Instance { get; private set; }

        private FaceWorkshopSettings settings;
        private FaceBooth booth;
        private PlayMakerFSM stages;
        private float nextLook, idleSince = -1f;

        public FaceBooth Booth => booth;
        public static bool Fighting => FaceBout.Running != null;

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
            if (Instance != null || !FaceWorkshopSettings.Instance.InThisBuild || FindAnyObjectByType<XROrigin>() == null) return;
            new GameObject("Face Workshop Session").AddComponent<FaceWorkshopSession>();
        }

        private void Awake()
        {
            Instance = this;
            settings = FaceWorkshopSettings.Instance;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (Time.unscaledTime < nextLook) return;
            nextLook = Time.unscaledTime + 0.25f;
            string why = NotNow();
            if (why != null)
            {
                idleSince = -1f;
                if (booth == null) return;
                if (FaceBout.Running != null) FaceBout.Running.Stop(why);
                Destroy(booth.gameObject);
                booth = null;
                return;
            }
            if (idleSince < 0f) idleSince = Time.unscaledTime;
            if (booth != null || Time.unscaledTime - idleSince < settings.idleSeconds) return;
            if (settings.booth == null)
            {
                Debug.LogWarning("[Face Workshop] No booth: run Tools > 429 Game > Face Workshop > Set Up Or Refresh.");
                enabled = false;
                return;
            }
            var made = Instantiate(settings.booth, settings.boothAt, Quaternion.Euler(0f, settings.boothYaw, 0f));
            made.name = settings.booth.name;
            if (!made.TryGetComponent(out booth)) return;
            booth.FightAsked += OnFight;
        }

        // Why the booth can't stand there now; null when it can.
        private string NotNow()
        {
            if (stages == null) stages = GameStages.Fsm();
            if (stages == null) return "no GAMESTAGES";
            string now = stages.ActiveStateName;
            if (System.Array.IndexOf(settings.idleStates, now) < 0) return "the game is in " + now;
            if (!Checkpoints.HasResumed) return "no save yet";
            if (Story.StoryDarkWalk.Darkness > 0.01f) return "the dark walk";
            var roof = Gates.GateExit.Global("Rooftop_Base");
            if (roof == null || !roof.activeInHierarchy) return "no start rooftop";
            if (DreamSession.IsAway) return "in Dreamland";
            if (Bonus.Practice.On && FaceBout.Running == null) return "a practice stage";
            return null;
        }

        /// <summary>Why no fight can start this moment (null: it can).</summary>
        public string WhyNoFight()
        {
            if (booth == null) return "no booth";
            if (FaceBout.Running != null) return "one is on";
            string why = NotNow();
            if (why != null) return why;
            if (settings.Boxer == null) return "no snowman (Set Up Or Refresh)";
            if (PauseMenu.IsPaused || PauseMenu.IsHeld || PauseMenu.IsOpeningBlocked) return "a menu is open";
            if (Checkpoints.IsDying || Enemies.BoxBomb.IsPlayerDown) return "the player is down";
            if (Gates.GateExit.Running) return "a gate is running";
            var road = FindAnyObjectByType<Runner.BackRoadRunner>();
            if (road != null && road.Now != Runner.BackRoadRunner.Phase.Waiting) return "the back road is open";
            return null;
        }

        private void OnFight()
        {
            string why = WhyNoFight();
            if (why != null) Debug.Log("[Face Workshop] No fight now: " + why + ".");
            else FaceBout.Begin(booth);
        }
    }
}
