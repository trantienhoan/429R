using System.Collections;
using Game.Locomotion;
using Game.Rooms;
using Unity.XR.CoreUtils;
using UnityEngine;

namespace Game.Story
{
    /// <summary>
    /// The ending after the final boss (user 2026-11-30: "Make it simple, make it fun. We beat the boss, the Fairy shows up
    /// with the spiral of green dust, congrats us for what us did, leave a chest and say 'We will meet again very
    /// soooooooon' as she teleports away. She should teleport first then the chest comes, or else that chest would fall on
    /// her head. Picking up the seed and the green smoke will show up. Thank you for playing credit starts and prepare to
    /// restart the game."). Started by the PlayMaker action Story Ending in GAMESTAGES "wait" (the boss's death goes there);
    /// it lives on its own object, so the new run's clean-up doesn't end it early. Numbers and words: Story Ending Settings.
    /// 1. Arrive Delay seconds later (once the purple hole has eaten), a spiral of green dust (three wisps of fairy dust,
    ///    each trailing glitter) closes in Fairy Distance in front of the player, inside the arena, and she pops out of it
    ///    in her green flash (Fairy.prefab, free: no cage, no lock tower, her green light from above), standing in the
    ///    green path's teleport circle (user: "use the teleport circle instead of this": her light's own floor circles are
    ///    off). The circle glows harder as she teleports away, then fades.
    /// 2. She waves, then cheers: her thank-you line and the green shower round the player; then her talk lines. Her
    ///    recorded voice only, no words on screen (user: "Don't do text").
    /// 3. She waves goodbye with her goodbye line ("We will meet again very soooooooon": Story Ending Settings' Goodbye
    ///    Voice, the user's recording to come) and teleports away (her flash, the dust flying off). Only then the end chest
    ///    (Treasure_Chest_GAMEOVER) drops from the sky where she was (kept Chest Clear metres off the player, so it never
    ///    lands on them).
    /// 4. Punched, it opens: its jackpot, the whole seed (The_Boss_Seed; taken: its green smoke and voice, Story Seed) and
    ///    its own Thank You For Playing (user: "the thanks for playing credit already have by opening the ending chest. no
    ///    need more text for that"): its GAMEOVER_Pos, held back until it opens, lets out the Thank_You_GAME_OVER banner
    ///    (its song, CONGRATULATIONS notice and fireworks). As the banner flies up ("GO UP!") the view fades to black; the
    ///    banner sets GAMEOVER, the new run starts, the player is put at the start spot while it's black, and the view
    ///    comes back once the new run has begun. (No banner: the seed taken, or gone unpicked, starts the new run.)
    /// </summary>
    public class StoryEnding : MonoBehaviour
    {
        private const string BannerSpot = "GAMEOVER_Pos";
        private const string ChestFsm = "Chest_Control";
        private const string BannerFlyUp = "GO UP!";
        private const string NewRunState = "Move to Fairy";
        private static readonly string[] RestartedStates = { "Restart Loop", "Recreate", "Checkpoint?", "Walk Tuttorial", NewRunState };

        [Tooltip("Seconds after the boss's death before she comes (the Story Ending action's).")]
        public float arriveDelay = 3f;

        private GameObject fairyPrefab;
        private GameObject chestPrefab;
        private Vector3 restartAt;
        private bool seedTaken;
        private StoryEndingSettings settings;

        private static StoryEnding running;

        /// <summary>The ending's step now (for tests).</summary>
        public static string Step => running != null ? running.step : "";

        /// <summary>The Fairy made for the ending (for tests).</summary>
        public static GameObject Fairy => running != null ? running.fairy : null;

        /// <summary>The end chest made where she was (for tests).</summary>
        public static GameObject Chest => running != null ? running.chest : null;

        /// <summary>The chest's Thank You For Playing banner once it's out (for tests).</summary>
        public static GameObject Banner => running != null ? running.banner : null;

        private string step = "waiting";
        private GameObject fairy;
        private GameObject chest;
        private GameObject banner;
        private FairyDust dust;
        private GreenPath circle;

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
            settings = StoryEndingSettings.Instance;
            var fairySettings = StoryFairySettings.Instance;

            // A few seconds after the boss's death, once the purple hole has done its eating.
            step = "waiting";
            yield return new WaitForSeconds(arriveDelay);
            for (float t = 0f; PurpleHole.Busy && t < 15f; t += Time.deltaTime) yield return null;

            var head = Camera.main != null ? Camera.main.transform : null;
            var spot = FairySpot(head, out float floor);

            // 1. The spiral of green dust closes in, and she pops out of it.
            step = "spiral";
            dust = FairyDust.Make(transform, settings.dustMaterial, settings.dustColour);
            circle = MakeCircle(spot);
            yield return Spiral(spot, floor);
            fairy = MakeFairy(spot, floor, head);
            var acts = fairy != null ? fairy.GetComponent<StoryFairyActs>() : null;
            if (acts != null)
            {
                step = "hello";
                acts.FlashHere();
                acts.PlayState(fairySettings.HelloState);
                yield return new WaitForSeconds(settings.helloSeconds);

                // 2. Congratulations: her thank-you and the green shower, then her talk lines.
                step = "congrats";
                acts.PlayState("cheer");
                float said = acts.Say(new[] { StoryFairySettings.Pick(fairySettings.ThankYouLines) }, 0f, 0f);
                float talk = settings.sayTalkLines ? acts.Say(fairySettings.TalkLines, said + fairySettings.TalkGap, fairySettings.TalkGap) : 0f;
                StoryShower.Play(StorySeedSettings.Instance);
                float cheerUntil = Time.time + Mathf.Max(said, 1.5f);
                float until = Time.time + Mathf.Max(settings.congratsSeconds, said, talk);
                bool talking = false;
                while (Time.time < until)
                {
                    if (!talking && talk > 0f && Time.time >= cheerUntil)
                    {
                        talking = true;
                        acts.PlayState("talk");
                    }
                    yield return null;
                }

                // 3. Goodbye: she waves with her goodbye line ("We will meet again very soooooooon"), and teleports away.
                step = "goodbye";
                float wave = acts.PlayState(fairySettings.GoodLuckState) ? acts.ClipLength(fairySettings.GoodLuckClip) : 0f;
                if (wave <= 0f && acts.PlayState(fairySettings.HelloState)) wave = 1.2f;
                float voice = settings.goodbyeVoice != null ? acts.Say(new[] { settings.goodbyeVoice }, 0f, 0f) : 0f;
                yield return new WaitForSeconds(Mathf.Max(wave - 0.1f, voice) + settings.goodbyeHold);

                step = "leave";
                if (circle != null) circle.Charge = 1f;
                acts.StartTeleport();
                for (float t = 0f; !acts.Gone && t < 4f; t += Time.deltaTime) yield return null;
                if (circle != null) circle.Leave(1.2f);
                StartCoroutine(FlyOff(acts.Middle(), floor));
                yield return new WaitForSeconds(settings.chestDelay);
            }
            else
            {
                if (circle != null) circle.Leave(1.2f);
                yield return FlyOff(spot + Vector3.up * settings.spiralHeight, floor);
            }
            if (fairy != null) Destroy(fairy, 1f);

            // Only now, she's gone: the chest drops where she was (never onto the player).
            step = "chest";
            chest = MakeChest(ClearOfPlayer(new Vector3(spot.x, floor, spot.z)), head);
            yield return DropChest(chest);

            // 4. Punched open: its own Thank You For Playing comes out; the view goes black as its banner flies up.
            step = "chest closed";
            yield return OpenedLetBannerOut();
            step = "thank you";
            var fade = HeadsetFade.Find();
            bool faded = false;
            for (float t = 0f; banner == null && t < 3f; t += Time.unscaledDeltaTime)
            {
                var show = FindAnyObjectByType<Game.VFX.FireworkShow>();
                if (show != null) banner = show.gameObject;
                yield return null;
            }
            if (banner != null)
            {
                var bannerFsm = banner.GetComponent<PlayMakerFSM>();
                for (float t = 0f; banner != null && !GameStages.GetBool("GAMEOVER") && t < 150f; t += Time.unscaledDeltaTime)
                {
                    if (!faded && bannerFsm != null && bannerFsm.ActiveStateName == BannerFlyUp && fade != null)
                    {
                        fade.FadeOut(settings.fadeSeconds);
                        faded = true;
                    }
                    yield return null;
                }
            }
            else yield return SeedTakenOrGone();

            // The next run, behind a black fade.
            step = "restart";
            if (!faded && fade != null) fade.FadeOut(settings.fadeSeconds);
            if (!faded) yield return new WaitForSeconds(settings.fadeSeconds + 0.1f);
            if (dust != null) Destroy(dust.gameObject);
            if (circle != null) Destroy(circle.gameObject);
            GameStages.SetBool("GAMEOVER", true, this);
            for (float t = 0f; !InState(RestartedStates) && t < 20f; t += Time.unscaledDeltaTime) yield return null;
            PutPlayerAtStart();
            for (float t = 0f; GameStages.ActiveState() != NewRunState && t < 20f; t += Time.unscaledDeltaTime) yield return null;
            PutPlayerAtStart();
            yield return new WaitForSeconds(0.8f);
            if (fade != null) fade.FadeIn(settings.fadeSeconds * 1.25f);
            step = "done";
            Destroy(gameObject, settings.fadeSeconds * 1.25f + 0.5f);
        }

        // The green path's teleport circle on her spot (its fairy ring, curtain, embers, glow, light and hum; a path of no
        // length, so only the circle shows). It shows itself as it appears.
        private static GreenPath MakeCircle(Vector3 spot)
        {
            var circle = GreenPath.Make(GreenPathSettings.Instance, spot, spot, false, 0f, spot, 0f);
            if (circle == null) return null;
            circle.name = "Fairy_Teleport_Circle";
            circle.PlaceZoneAt(spot);
            return circle;
        }

        // Green wisps spiral in round her spot, rising and closing in to where she'll be.
        private IEnumerator Spiral(Vector3 spot, float floor)
        {
            PlayAt(settings.spiralSound, spot + Vector3.up * settings.spiralHeight, settings.spiralVolume);
            int n = Mathf.Max(1, settings.spiralWisps);
            float seconds = settings.spiralSeconds;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = t / seconds;
                float ease = Mathf.SmoothStep(0f, 1f, k);
                float r = settings.spiralRadius * (1f - ease) + 0.05f;
                float y = floor + Mathf.Lerp(0.15f, settings.spiralHeight, ease);
                for (int i = 0; i < n; i++)
                {
                    float a = (i / (float)n + k * settings.spiralTurns) * Mathf.PI * 2f;
                    var at = new Vector3(spot.x + Mathf.Cos(a) * r, y, spot.z + Mathf.Sin(a) * r);
                    var along = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a));
                    dust.Wisp(at, along, settings.spiralStrength * Mathf.Clamp01(k * 5f), Time.deltaTime);
                }
                yield return null;
            }
        }

        // As she goes the dust flies off from where she was, spiralling out and up.
        private IEnumerator FlyOff(Vector3 from, float floor)
        {
            int n = Mathf.Max(1, settings.spiralWisps);
            const float seconds = 1.1f;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = t / seconds;
                float r = Mathf.Lerp(0.05f, settings.spiralRadius * 1.2f, k);
                float y = from.y + 1.8f * k * k;
                for (int i = 0; i < n; i++)
                {
                    float a = (i / (float)n - k * 1.2f) * Mathf.PI * 2f;
                    var at = new Vector3(from.x + Mathf.Cos(a) * r, y, from.z + Mathf.Sin(a) * r);
                    var along = new Vector3(Mathf.Sin(a), 0.6f, -Mathf.Cos(a)).normalized;
                    if (dust != null) dust.Wisp(at, along, settings.spiralStrength * (1f - k), Time.deltaTime);
                }
                yield return null;
            }
        }

        // The chest falls from the sky onto where she was, and lands with a puff, a thump and a little shake.
        private IEnumerator DropChest(GameObject made)
        {
            if (made == null) yield break;
            var body = made.transform;
            var land = body.position;
            float height = settings.chestDropHeight, speed = 0f;
            while (height > 0f && made != null)
            {
                speed += 9.81f * Time.deltaTime;
                height -= speed * Time.deltaTime;
                body.position = land + Vector3.up * Mathf.Max(0f, height);
                yield return null;
            }
            if (settings.landPuff != null)
            {
                var puff = Instantiate(settings.landPuff, land + Vector3.up * 0.05f, Quaternion.identity, SpawnedStuff());
                puff.transform.localScale *= settings.landPuffSize;
                Destroy(puff, 4f);
            }
            PlayAt(settings.landSound, land, settings.landVolume);
            ShakeView("ShakeSmall");
        }

        // Waits for the chest to be punched open (its Chest_Control past waiting for the hit), then lets its Thank You For
        // Playing out (GAMEOVER_Pos, held back since it was made). Gone without opening: nothing.
        private IEnumerator OpenedLetBannerOut()
        {
            PlayMakerFSM control = null;
            if (chest != null)
                foreach (var fsm in chest.GetComponents<PlayMakerFSM>())
                    if (fsm.FsmName == ChestFsm) control = fsm;
            while (chest != null && control != null)
            {
                string state = control.ActiveStateName;
                if (state != "Init" && state != "Play_Smoke_n_Wait")
                {
                    foreach (var part in chest.GetComponentsInChildren<Transform>(true))
                        if (part.name == BannerSpot) part.gameObject.SetActive(true);
                    yield break;
                }
                yield return null;
            }
        }

        // No banner: the seed taken, or gone unpicked (its own wait ran out), then After Seed Seconds.
        private IEnumerator SeedTakenOrGone()
        {
            bool seen = false;
            float goneFor = 0f, nextLook = 0f;
            while (!seedTaken)
            {
                if (Time.time >= nextLook)
                {
                    nextLook = Time.time + 0.25f;
                    bool here = WholeSeedHere();
                    if (here) { seen = true; goneFor = 0f; }
                    else if (seen && (goneFor += 0.25f) >= 1f) break;
                }
                yield return null;
            }
            yield return new WaitForSeconds(settings.afterSeedSeconds);
        }

        // The whole seed (The_Boss_Seed, from the chest) is out.
        private static bool WholeSeedHere()
        {
            foreach (var seed in FindObjectsByType<StorySeed>(FindObjectsSortMode.None))
                if (seed.WholeSeed) return true;
            return false;
        }

        // The chest's spot, moved straight away from the player if they stand closer than Chest Clear to it (it falls from
        // the sky and opens on any touch).
        private Vector3 ClearOfPlayer(Vector3 at)
        {
            var head = Camera.main != null ? Camera.main.transform.position : at;
            var away = at - head;
            away.y = 0f;
            if (away.magnitude >= settings.chestClear) return at;
            var dir = away.sqrMagnitude > 0.0001f ? away.normalized : Vector3.forward;
            var moved = new Vector3(head.x, at.y, head.z) + dir * settings.chestClear;
            var border = FindAnyObjectByType<BossArenaBorder>();
            if (border == null) return moved;
            var centre = border.transform.position;
            var half = border.halfSize - Vector2.one * Mathf.Min(settings.edgeMargin, 1f);
            moved.x = Mathf.Clamp(moved.x, centre.x - Mathf.Max(0.5f, half.x), centre.x + Mathf.Max(0.5f, half.x));
            moved.z = Mathf.Clamp(moved.z, centre.z - Mathf.Max(0.5f, half.y), centre.z + Mathf.Max(0.5f, half.y));
            return moved;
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
            var spot = from + forward.normalized * settings.fairyDistance;
            if (border != null)
            {
                var half = border.halfSize - Vector2.one * settings.edgeMargin;
                spot.x = Mathf.Clamp(spot.x, centre.x - Mathf.Max(0.5f, half.x), centre.x + Mathf.Max(0.5f, half.x));
                spot.z = Mathf.Clamp(spot.z, centre.z - Mathf.Max(0.5f, half.y), centre.z + Mathf.Max(0.5f, half.y));
            }
            spot.y = floor;
            return spot;
        }

        // The Fairy, free: no cage, lock tower or jail beams, her green light from above on (without its floor circles: the
        // teleport circle is under her), her own FSM (help calls, the old reward) and her big touch trigger off. Made under
        // an inactive holder so nothing of hers starts first.
        private GameObject MakeFairy(Vector3 spot, float floor, Transform head)
        {
            var look = head != null ? Vector3.ProjectOnPlane(head.position - spot, Vector3.up) : Vector3.back;
            var turn = look.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(look.normalized, Vector3.up) : Quaternion.identity;
            return MakeFree(fairyPrefab, "Fairy(Ending)", new Vector3(spot.x, floor + 0.07f, spot.z), turn, true);
        }

        /// <summary>
        /// The Fairy, free, made here (also for her last chance at the boss), with her green light from above or without it.
        /// Null without her prefab.
        /// </summary>
        internal static GameObject MakeFree(GameObject prefab, string called, Vector3 at, Quaternion turn, bool lightFromAbove)
        {
            if (prefab == null) return null;
            var holder = new GameObject("Story Ending Fairy Holder");
            holder.SetActive(false);
            var made = Instantiate(prefab, at, turn, holder.transform);
            made.name = called;
            foreach (var fsm in made.GetComponents<PlayMakerFSM>()) fsm.enabled = false;
            foreach (var col in made.GetComponents<Collider>()) col.enabled = false;
            if (made.TryGetComponent(out Rigidbody body)) body.isKinematic = true;
            foreach (Transform child in made.transform)
            {
                if (child.name == "The_Cage" || child.name == "Fairy_Lock_Tower" || child.name == "Spot Light")
                    child.gameObject.SetActive(false);
                else if (child.name == "Spot Light_2")
                {
                    child.gameObject.SetActive(lightFromAbove);
                    HideFloorCircles(child);
                }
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

        // Her green light's floor glow (Area_star_ellow's own glow and its 'circles'); its beam, stars and points stay.
        private static void HideFloorCircles(Transform light)
        {
            foreach (var part in light.GetComponentsInChildren<Transform>(true))
            {
                if (part.name == "circles") part.gameObject.SetActive(false);
                else if (part.name.StartsWith("Area_star") && part.TryGetComponent(out ParticleSystemRenderer look)) look.enabled = false;
            }
        }

        // The end chest where she was, facing the player; its Thank You For Playing (GAMEOVER_Pos) held back until it opens.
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

        // A camera shake event sent to the main camera's Info FSM (ShakeSmall, ShakeMed, ShakeBigger).
        private static void ShakeView(string eventName)
        {
            var cam = HutongGames.PlayMaker.FsmVariables.GlobalVariables.FindFsmGameObject("MainCam");
            if (cam == null || cam.Value == null) return;
            foreach (var fsm in cam.Value.GetComponents<PlayMakerFSM>())
                if (fsm.FsmName == "Info") fsm.SendEvent(eventName);
        }

        // A 3D sound here, on its own object.
        private static void PlayAt(AudioClip clip, Vector3 at, float volume)
        {
            if (clip == null) return;
            var go = new GameObject("Story_Ending_Sound");
            go.transform.position = at;
            var source = go.AddComponent<AudioSource>();
            source.spatialBlend = 1f;
            source.minDistance = 2f;
            source.maxDistance = 30f;
            source.dopplerLevel = 0f;
            source.clip = clip;
            source.volume = volume;
            source.Play();
            Destroy(go, clip.length + 0.2f);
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
