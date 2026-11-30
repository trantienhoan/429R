using System.Collections;
using Game.Locomotion;
using Game.Menus;
using Game.Rooms;
using Unity.XR.CoreUtils;
using UnityEngine;

namespace Game.Story
{
    /// <summary>
    /// The ending after the final boss (user 2026-11-30: "after the boss Dies, few seconds after that, the Green fairy
    /// comes, congrats us, say few words, then goes away leave behind the chest, Player hit the chest, pick up the seed
    /// and restart the game. That's the flow."). Started by the PlayMaker action Story Ending in GAMESTAGES "wait" (the
    /// boss's death goes there); it lives on its own object, so the new run's clean-up doesn't end it early.
    /// 1. Arrive Delay seconds later (and once the purple hole has eaten), the Fairy (Fairy.prefab, free: no cage, no
    ///    lock tower, her green light from above) flashes in Fairy Distance in front of the player, inside the arena.
    /// 2. Hello, then she cheers (a thank-you line, the green shower round the player), then talks (her talk lines)
    ///    while the CONGRATULATIONS notice shows; she stays until it is closed (Most Talk Seconds at most).
    /// 3. She teleports away (her green flash) and the end chest (Treasure_Chest_GAMEOVER, its GAME OVER banner left
    ///    out) drops where she was. Punched, it opens (its jackpot) and gives the whole seed (The_Boss_Seed).
    /// 4. The seed taken (its smoke and voice): the view fades to black, GAMESTAGES GAMEOVER starts the new run, the
    ///    player is put at the start spot while it's black, and the view comes back once the new run has begun.
    /// </summary>
    public class StoryEnding : MonoBehaviour
    {
        private const string BannerSpot = "GAMEOVER_Pos";
        private const string NewRunState = "Move to Fairy";
        private static readonly string[] RestartedStates = { "Restart Loop", "Recreate", "Checkpoint?", "Walk Tuttorial", NewRunState };

        [Tooltip("Seconds after the boss's death before she comes.")]
        public float arriveDelay = 3f;
        [Tooltip("How far in front of the player she comes (metres).")]
        public float fairyDistance = 2.2f;
        [Tooltip("She (and the chest) stay at least this far inside the arena's border (metres).")]
        public float edgeMargin = 2f;
        [Tooltip("Seconds for her hello before she cheers.")]
        public float helloSeconds = 1.6f;
        [Tooltip("Least seconds she cheers.")]
        public float cheerSeconds = 3f;
        [Tooltip("Least seconds she talks.")]
        public float leastTalkSeconds = 5f;
        [Tooltip("Most seconds she talks waiting for the notice to be closed.")]
        public float mostTalkSeconds = 40f;
        [Tooltip("Seconds after the seed is taken before the view fades (its smoke and voice).")]
        public float afterSeedSeconds = 1.5f;
        [Tooltip("Seconds to fade to black, and back.")]
        public float fadeSeconds = 1.2f;

        private GameObject fairyPrefab;
        private GameObject chestPrefab;
        private Vector3 restartAt;
        private bool seedTaken;

        private static StoryEnding running;

        /// <summary>The ending's step now (for tests).</summary>
        public static string Step => running != null ? running.step : "";

        /// <summary>The Fairy made for the ending (for tests).</summary>
        public static GameObject Fairy => running != null ? running.fairy : null;

        /// <summary>The end chest made where she was (for tests).</summary>
        public static GameObject Chest => running != null ? running.chest : null;

        private string step = "waiting";
        private GameObject fairy;
        private GameObject chest;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => running = null;

        /// <summary>Starts the ending (once at a time). False if one is running already or a prefab is missing.</summary>
        public static bool Begin(GameObject fairyPrefab, GameObject chestPrefab, Vector3 restartAt, float arriveDelay)
        {
            if (running != null) return false;
            if (fairyPrefab == null || chestPrefab == null)
            {
                Debug.LogWarning("[Story Ending] No Fairy or chest prefab: the ending can't run.");
                return false;
            }
            var go = new GameObject("Story Ending");
            running = go.AddComponent<StoryEnding>();
            running.fairyPrefab = fairyPrefab;
            running.chestPrefab = chestPrefab;
            running.restartAt = restartAt;
            running.arriveDelay = arriveDelay;
            return true;
        }

        private void OnEnable() => StorySeed.WholeSeedTaken += OnSeedTaken;

        private void OnDisable() => StorySeed.WholeSeedTaken -= OnSeedTaken;

        private void OnDestroy()
        {
            if (running == this) running = null;
        }

        private void Start() => StartCoroutine(Run());

        private void OnSeedTaken(StorySeed seed) => seedTaken = true;

        private IEnumerator Run()
        {
            // 1. A few seconds after the boss's death, once the purple hole has done its eating.
            step = "waiting";
            yield return new WaitForSeconds(arriveDelay);
            for (float t = 0f; PurpleHole.Busy && t < 15f; t += Time.deltaTime) yield return null;

            var head = Camera.main != null ? Camera.main.transform : null;
            var spot = FairySpot(head, out float floor);
            fairy = MakeFairy(spot, floor, head);
            var acts = fairy != null ? fairy.GetComponent<StoryFairyActs>() : null;
            var settings = StoryFairySettings.Instance;
            if (acts != null)
            {
                step = "hello";
                acts.FlashHere();
                acts.Greet();
                yield return new WaitForSeconds(helloSeconds);

                // 2. She cheers (thank you), the green shower round the player, then talks while the notice shows.
                step = "cheer";
                acts.PlayState("cheer");
                float said = acts.Say(new[] { StoryFairySettings.Pick(settings.ThankYouLines) }, 0f, 0f);
                StoryShower.Play(StorySeedSettings.Instance);
                yield return new WaitForSeconds(Mathf.Max(cheerSeconds, said));

                step = "talk";
                acts.PlayState("talk");
                float talk = acts.Say(settings.TalkLines, 0f, settings.TalkGap);
                bool notice = CongratulationWarning.ShowInScene();
                var warning = notice ? FindAnyObjectByType<CongratulationWarning>(FindObjectsInactive.Include) : null;
                float started = Time.time;
                while (Time.time - started < mostTalkSeconds)
                {
                    float since = Time.time - started;
                    bool reading = warning != null && warning.enabled;
                    if (since >= Mathf.Max(leastTalkSeconds, talk) && !reading) break;
                    yield return null;
                }

                // 3. She goes, leaving the chest where she was.
                step = "leave";
                acts.PlayIdle();
                yield return new WaitForSeconds(0.4f);
                acts.StartTeleport();
                for (float t = 0f; !acts.Gone && t < 4f; t += Time.deltaTime) yield return null;
                yield return new WaitForSeconds(0.5f);
            }
            if (fairy != null) Destroy(fairy, 1f);

            step = "chest";
            chest = MakeChest(new Vector3(spot.x, floor, spot.z), head);

            // 4. The seed taken: the next run, behind a black fade.
            step = "seed";
            while (!seedTaken) yield return null;
            step = "restart";
            yield return new WaitForSeconds(afterSeedSeconds);
            var fade = HeadsetFade.Find();
            if (fade != null) fade.FadeOut(fadeSeconds);
            yield return new WaitForSeconds(fadeSeconds + 0.1f);
            GameStages.SetBool("GAMEOVER", true, this);
            for (float t = 0f; !InState(RestartedStates) && t < 20f; t += Time.unscaledDeltaTime) yield return null;
            PutPlayerAtStart();
            for (float t = 0f; GameStages.ActiveState() != NewRunState && t < 20f; t += Time.unscaledDeltaTime) yield return null;
            PutPlayerAtStart();
            yield return new WaitForSeconds(0.8f);
            if (fade != null) fade.FadeIn(fadeSeconds * 1.25f);
            step = "done";
            Destroy(gameObject, fadeSeconds * 1.25f + 0.5f);
        }

        // In front of the player (flat), inside the arena's border by Edge Margin; the floor's height there.
        private Vector3 FairySpot(Transform head, out float floor)
        {
            var border = FindAnyObjectByType<BossArenaBorder>();
            Vector3 centre = border != null ? border.transform.position : Vector3.zero;
            floor = border != null ? border.transform.TransformPoint(new Vector3(0f, border.floorY, 0f)).y : 0f;
            Vector3 from = head != null ? head.position : centre;
            var forward = head != null ? Vector3.ProjectOnPlane(head.forward, Vector3.up) : Vector3.forward;
            if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;
            var spot = from + forward.normalized * fairyDistance;
            if (border != null)
            {
                var half = border.halfSize - Vector2.one * edgeMargin;
                spot.x = Mathf.Clamp(spot.x, centre.x - Mathf.Max(0.5f, half.x), centre.x + Mathf.Max(0.5f, half.x));
                spot.z = Mathf.Clamp(spot.z, centre.z - Mathf.Max(0.5f, half.y), centre.z + Mathf.Max(0.5f, half.y));
            }
            spot.y = floor;
            return spot;
        }

        // The Fairy, free: no cage, lock tower or jail beams, her green light from above on, her own FSM (help calls,
        // the old reward) and her big touch trigger off. Made under an inactive holder so nothing of hers starts first.
        private GameObject MakeFairy(Vector3 spot, float floor, Transform head)
        {
            var holder = new GameObject("Story Ending Fairy Holder");
            holder.SetActive(false);
            var look = head != null ? Vector3.ProjectOnPlane(head.position - spot, Vector3.up) : Vector3.back;
            var turn = look.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(look.normalized, Vector3.up) : Quaternion.identity;
            var made = Instantiate(fairyPrefab, new Vector3(spot.x, floor + 0.07f, spot.z), turn, holder.transform);
            made.name = "Fairy(Ending)";
            foreach (var fsm in made.GetComponents<PlayMakerFSM>()) fsm.enabled = false;
            foreach (var col in made.GetComponents<Collider>()) col.enabled = false;
            if (made.TryGetComponent(out Rigidbody body)) body.isKinematic = true;
            foreach (Transform child in made.transform)
            {
                if (child.name == "The_Cage" || child.name == "Fairy_Lock_Tower" || child.name == "Spot Light")
                    child.gameObject.SetActive(false);
                else if (child.name == "Spot Light_2") child.gameObject.SetActive(true);
            }
            foreach (var voice in made.GetComponents<AudioSource>()) voice.mute = true;
            var acts = made.GetComponent<StoryFairyActs>();
            if (acts == null) acts = made.AddComponent<StoryFairyActs>();
            made.transform.SetParent(SpawnedStuff(), true);
            Destroy(holder);
            var weak = made.GetComponent<StoryWeakFairy>();
            if (weak != null) weak.Free();
            acts.BeFree();
            return made;
        }

        // The end chest where she was, facing the player; its GAME OVER banner left out (the seed restarts the game).
        private GameObject MakeChest(Vector3 at, Transform head)
        {
            var look = head != null ? Vector3.ProjectOnPlane(head.position - at, Vector3.up) : Vector3.back;
            var turn = look.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(look.normalized, Vector3.up) : Quaternion.identity;
            var made = Instantiate(chestPrefab, at, turn, SpawnedStuff());
            foreach (var part in made.GetComponentsInChildren<Transform>(true))
                if (part.name == BannerSpot) part.gameObject.SetActive(false);
            return made;
        }

        private static Transform SpawnedStuff()
        {
            var stuff = HutongGames.PlayMaker.FsmVariables.GlobalVariables.FindFsmGameObject("CurrentlySpawnedStuffs");
            return stuff != null && stuff.Value != null ? stuff.Value.transform : null;
        }

        private static bool InState(string[] states)
        {
            string now = GameStages.ActiveState();
            foreach (var s in states)
                if (s == now) return true;
            return false;
        }

        // The player back at the start spot (as a death's restart does), while it's black.
        private void PutPlayerAtStart()
        {
            var origin = FindAnyObjectByType<XROrigin>();
            if (origin == null) return;
            var launch = origin.GetComponent<Game.Combat.PlayerLaunch>();
            if (launch != null) launch.Stop();
            if (origin.TryGetComponent(out CharacterController cc)) cc.enabled = false;
            origin.transform.position = restartAt;
            if (cc != null) cc.enabled = true;
        }
    }
}
