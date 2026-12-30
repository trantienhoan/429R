using System;
using System.Collections;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Dreamland
{
    /// <summary>
    /// The one owner of a visit to Dreamland (user's plan, docs/429-Dreamland.md): Outside -> Entering -> Visiting -> Leaving ->
    /// Outside. It makes itself when the game scene loads (nothing to save in the scene), shows the sleeping pumpkin while the
    /// start rooftop is idle (only for a save that has played all three gates: Locked), and for a visit loads the island prefab
    /// far from every stage, moves the player's own rig there and back, and puts to sleep only what could reach them: the start
    /// pumpkin's 5-minute boss timer, the fall damage, the Christmas snow, the sky's flyers, the story's laughs. The game's save, GAMESTAGES, EXP and inventory aren't touched: a visit is outside
    /// the campaign. The shop, wrist inventory, level menu and throw count ask Is Away and stay shut.
    /// </summary>
    [DisallowMultipleComponent]
    public class DreamSession : MonoBehaviour
    {
        public enum Phase { Outside, Entering, Visiting, Leaving }

        public static DreamSession Instance { get; private set; }
        /// <summary>From the fade out on the rooftop to the player's return there.</summary>
        public static bool IsAway => Instance != null && Instance.phase != Phase.Outside;
        public static event Action<Phase> Changed;
        /// <summary>The Fairy's board shows the Dreamland card: the way in is open.</summary>
        public static bool HasFairyCard => Instance != null && Instance.settings.fairyCard && Instance.entrance != null && Instance.Locked() == null;
        /// <summary>Said once, in gold, on the results of the round that opened the way (GPT's review, 2026-12-29: a landmark; owner: "little moon", as a big one hangs in the sky).</summary>
        public const string Earned = "Find the little moon on the rooftop.";

        private Phase phase;
        private DreamSettings settings;
        private DreamEntrance entrance;
        private DreamIsland island;
        private readonly DreamSuspend asleep = new();
        private readonly DreamLook look = new();
        private float nextLook, idleSince = -1f;
        private Vector3 marker;
        private float markerYaw;
        private PlayMakerFSM stages;
        private XROrigin origin;

        public Phase Now => phase;
        public DreamIsland Island => island;
        public DreamEntrance Entrance => entrance;
        public DreamLook Look => look;
        public int Visits { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            Changed = null;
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
            // (GAMESTAGES itself only says where it is once it has started.)
            if (Instance != null || !DreamSettings.Instance.InThisBuild || FindAnyObjectByType<XROrigin>() == null) return;
            new GameObject("Dreamland Session").AddComponent<DreamSession>();
        }

        private void Awake()
        {
            Instance = this;
            settings = DreamSettings.Instance;
        }

        // The scene goes (Re-Dream, quit): nothing of a visit outlives it.
        private void OnDestroy()
        {
            Game.Menus.PauseMenu.AllowOpening(this);
            Game.Runner.WorldEdgeHold.Release(this);
            look.Forget();
            if (Instance == this) Instance = null;
        }

        private void Set(Phase next)
        {
            phase = next;
            Changed?.Invoke(next);
        }

        private void Update()
        {
            if (phase == Phase.Visiting)
            {
                look.Keep();
                // The game itself moved on (nothing on the island can do that): back at once.
                if (Time.unscaledTime >= nextLook)
                {
                    nextLook = Time.unscaledTime + 0.5f;
                    if (island == null || !OnIdleState()) Leave();
                }
                return;
            }
            if (phase != Phase.Outside || Time.unscaledTime < nextLook) return;
            nextLook = Time.unscaledTime + 0.25f;
            bool idle = OnIdleState() && Game.Story.StoryDarkWalk.Darkness <= 0.01f && RooftopStands() && Locked() == null;
            if (!idle)
            {
                idleSince = -1f;
                if (entrance != null) Destroy(entrance.gameObject);
                entrance = null;
                return;
            }
            // (A gate's game, its results and the way home, a practice stage: the rooftop only looks idle.)
            if (Game.Adventure.FreePlay.On || Game.Bonus.Practice.On)
            {
                idleSince = -1f;
                return;
            }
            if (idleSince < 0f) idleSince = Time.unscaledTime;
            if (entrance == null && Time.unscaledTime - idleSince >= settings.idleSeconds) OpenEntrance();
        }

        /// <summary>Why this save has no way in at all, or null: the one question for the sleeper, the Fairy's card and going in.
        /// (Never for coming home: a visit that's on is left as ever.)</summary>
        private string Locked()
        {
            if (!Game.Saving.SaveManager.IsLoaded || !Game.Saving.Checkpoints.HasResumed) return "the save isn't loaded yet";
            if (settings.requireAllGates && Game.Adventure.FreePlayBests.GatesDone != Game.Adventure.FreePlayBests.AllGates) return "not every gate has been played";
            return null;
        }

        private bool OnIdleState()
        {
            if (stages == null) stages = GameStages.Fsm();
            if (stages == null) return false;
            string now = stages.ActiveStateName;
            foreach (string s in settings.idleStates)
                if (s == now) return true;
            return false;
        }

        private static bool RooftopStands()
        {
            var roof = Game.Gates.GateExit.Global("Rooftop_Base");
            return roof != null && roof.activeInHierarchy;
        }

        private void OpenEntrance()
        {
            if (Locked() != null) return;
            var prefab = Resources.Load<GameObject>(DreamSettings.EntranceResource);
            if (prefab == null)
            {
                Debug.LogWarning("[Dreamland] No entrance prefab: run Tools > 429 Game > Dreamland > Build Or Refresh.");
                enabled = false;
                return;
            }
            var made = Instantiate(prefab, settings.entranceAt, Quaternion.Euler(0f, settings.entranceYaw, 0f));
            entrance = made.GetComponent<DreamEntrance>();
        }

        // ------------------------------------------------------------------------------------------------ in

        /// <summary>Why the player can't go in now; null when they can.</summary>
        public string WhyNot()
        {
            if (phase != Phase.Outside) return "already " + phase;
            if (!OnIdleState()) return "the rooftop isn't idle (" + GameStages.ActiveState() + ")";
            if (Game.Story.StoryDarkWalk.Darkness > 0.01f) return "the dark walk is on";
            if (Game.Menus.OpeningCutscene.IsPlaying || Game.Menus.HealthWarning.IsShowing) return "the opening is on";
            string locked = Locked();
            if (locked != null) return locked;
            if (Game.Adventure.FreePlay.On || Game.Bonus.Practice.On) return "a game is on";
            if (Game.Menus.PauseMenu.IsPaused || Game.Menus.PauseMenu.IsHeld || Game.Menus.PauseMenu.IsOpeningBlocked) return "a menu or notice is open";
            if (Game.Saving.Checkpoints.IsDying || Game.Enemies.BoxBomb.IsPlayerDown) return "the player is down";
            if (Game.Gates.GateExit.Running) return "a gate is running";
            var fade = Game.Locomotion.HeadsetFade.Find();
            if (fade != null && (fade.IsFading || fade.Alpha > 0.01f)) return "the view is fading";
            var road = FindAnyObjectByType<Game.Runner.BackRoadRunner>();
            if (road != null && road.Now != Game.Runner.BackRoadRunner.Phase.Waiting) return "the back road is open";
            if (EnemyNear()) return "an enemy is near";
            return null;
        }

        private bool EnemyNear()
        {
            var cam = Camera.main;
            if (cam == null) return true;
            foreach (var e in FindObjectsByType<Game.Combat.EnemyHitDamage>(FindObjectsSortMode.None))
            {
                // The start pumpkin and the furniture aren't a fight.
                if (e.IsFurniture || !e.CountsAsKill || e.GetComponentInParent<Game.Enemies.SpiderBrain>() == null && !e.name.StartsWith("pumpkin_boss")) continue;
                if ((e.transform.position - cam.transform.position).sqrMagnitude < settings.enemyRange * settings.enemyRange) return true;
            }
            return false;
        }

        public bool TryEnter()
        {
            string why = WhyNot();
            if (why != null)
            {
                Debug.Log("[Dreamland] Not now: " + why + ".");
                return false;
            }
            StartCoroutine(Enter());
            return true;
        }

        private IEnumerator Enter()
        {
            Set(Phase.Entering);
            Game.Menus.PauseMenu.BlockOpening(this);
            var fade = Game.Locomotion.HeadsetFade.Find();
            origin = FindAnyObjectByType<XROrigin>();
            if (fade != null) fade.FadeOut(settings.fadeOutSeconds);
            var loading = Resources.LoadAsync<GameObject>(DreamSettings.IslandResource);
            yield return new WaitForSecondsRealtime(settings.fadeOutSeconds + 0.1f);
            while (!loading.isDone) yield return null;

            var prefab = loading.asset as GameObject;
            // The game moved on or a rooftop notice came up during the fade, or there's no island: stay on the rooftop, as if
            // nothing happened.
            if (prefab == null || origin == null || !OnIdleState() || Game.Menus.PauseMenu.IsPaused || Game.Menus.PauseMenu.IsHeld)
            {
                Debug.LogWarning("[Dreamland] Couldn't go in" + (prefab == null ? ": no island prefab (Dreamland > Build Or Refresh)." : "."));
                BackOutside(fade);
                yield break;
            }

            // What they hold stays here, by the entrance.
            DreamTravel.LetGo(origin);
            var stand = entrance != null ? entrance.marker : null;
            marker = stand != null ? stand.position : origin.transform.position;
            markerYaw = stand != null ? stand.eulerAngles.y : 0f;

            string failed = null;
            try
            {
                Sleep();
                var made = Instantiate(prefab, settings.islandAt, Quaternion.identity);
                made.name = prefab.name;
                island = made.GetComponent<DreamIsland>();
                if (island == null) failed = "the island prefab has no Dream Island";
                else
                {
                    Game.Runner.WorldEdgeHold.Hold(this);
                    look.Take(settings.seeingDistance);
                    island.Open(this, origin);
                    if (!DreamTravel.Place(origin, island.Arrival.position, island.Arrival.eulerAngles.y)) failed = "no rig";
                }
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                failed = e.Message;
            }
            yield return null;
            if (failed != null)
            {
                Debug.LogWarning("[Dreamland] Couldn't go in: " + failed + ". Back on the rooftop.");
                yield return ComeBack(fade);
                yield break;
            }
            Visits++;
            Set(Phase.Visiting);
            Game.Menus.PauseMenu.AllowOpening(this);
            if (fade != null) fade.FadeIn(settings.fadeInSeconds);
            Debug.Log($"[Dreamland] In (visit {Visits}); {asleep.Count} things of the rooftop asleep.");
        }

        // Only what could reach the player out there, or would go on without them.
        private void Sleep()
        {
            // (Back on, the charm starts over: a hand that happens to be there on the return doesn't count.)
            if (entrance != null) asleep.Off(entrance.gameObject);
            asleep.Off(origin.GetComponent<Game.Locomotion.FallOutOfWorld>());
            foreach (var fsm in FindObjectsByType<PlayMakerFSM>(FindObjectsSortMode.None))
                if (fsm.FsmName == "Wait and Transform") asleep.Off(fsm);
            var snow = Game.Themes.ThemeSnowfall.Current;
            if (snow != null) asleep.Off(snow.gameObject);
            foreach (var flyers in FindObjectsByType<Game.Lighting.SkyFlyers>(FindObjectsSortMode.None)) asleep.Off(flyers.gameObject);
            // The rooftop's own music that would be heard anywhere (the island isn't there yet, so none of its).
            foreach (var a in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
                if (a.isPlaying && a.spatialBlend < 0.5f && a.clip != null && (a.loop || a.clip.length > 15f)) asleep.Hush(a);
            foreach (string name in new[] { "Story_Laugh_Chill", "Story_Giant_Hints" }) asleep.Off(GameObject.Find(name));
        }

        // ------------------------------------------------------------------------------------------------ out

        /// <summary>Back to the rooftop, outside the entrance: the arch, the pause menu, or the game moving on.</summary>
        public void Leave()
        {
            if (phase != Phase.Visiting) return;
            StartCoroutine(GoOut());
        }

        private IEnumerator GoOut()
        {
            Set(Phase.Leaving);
            Game.Menus.PauseMenu.BlockOpening(this);
            var fade = Game.Locomotion.HeadsetFade.Find();
            if (fade != null) fade.FadeOut(settings.fadeOutSeconds);
            yield return new WaitForSecondsRealtime(settings.fadeOutSeconds + 0.1f);
            yield return ComeBack(fade);
        }

        // In the black: the island goes first (with all its callbacks), then the rooftop is as it was.
        private IEnumerator ComeBack(Game.Locomotion.HeadsetFade fade)
        {
            if (island != null)
            {
                DreamTravel.LetGo(origin, island.transform);
                island.Close();
                for (int i = DreamToy.All.Count - 1; i >= 0; i--)
                    if (!DreamToy.All[i].transform.IsChildOf(island.transform)) Destroy(DreamToy.All[i].gameObject);
                island.gameObject.SetActive(false);
                Destroy(island.gameObject);
            }
            island = null;
            DreamTravel.Place(origin, marker, markerYaw);
            look.GiveBack();
            yield return null;
            Physics.SyncTransforms();
            asleep.Restore();
            Game.Runner.WorldEdgeHold.Release(this);   // (it closes once the player is back inside)
            yield return Resources.UnloadUnusedAssets();
            BackOutside(fade);
            Debug.Log("[Dreamland] Back on the rooftop.");
        }

        private void BackOutside(Game.Locomotion.HeadsetFade fade)
        {
            idleSince = Time.unscaledTime;
            Set(Phase.Outside);
            Game.Menus.PauseMenu.AllowOpening(this);
            if (fade != null) fade.FadeIn(settings.fadeInSeconds);
        }
    }
}
