using System.Collections;
using Game.Enemies;
using Game.Locomotion;
using Game.Saving;
using UnityEngine;

namespace Game.Story
{
    /// <summary>
    /// The Fairy's last chance (owner, 2026-12-29: "after beating the boss 1st time and the Fairy is rescused, when Player is
    /// about to die in boss fight, give a high chance for Fairy to come and give life for the Player").
    /// - Only in the last boss's own fight, and only once she's free in this save slot: the first win is the Knight's own.
    /// - Asked when the death would be a game over: no lucky coin left, or they all came up skulls (Try Revive). A clover gets
    ///   the player up as always and leaves her chance alone.
    /// - Asked once a fight (Checkpoints.FairyChance, kept with the run), and written down before anything shows.
    /// - She flashes in before the player, arms out, her light goes into their chest, she's gone, and they get up (Player
    ///   Revive) with most of their health, and hit harder for a few seconds (Fairy Boost). The giant reels where it stands
    ///   for a second.
    /// - No words: her light says it. Anything missing (her model, the dust, the camera) only leaves that out.
    /// Numbers: Assets/Resources/Fairy Last Chance.asset.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public class FairyLastChance : MonoBehaviour
    {
        private const string BossState = "BOSS";

        /// <summary>For tests: how the next roll comes out (then it's a real one again).</summary>
        public static bool? ForceNext;

        /// <summary>Why she wasn't asked the last time ("" = she was).</summary>
        public static string LastNo { get; private set; } = "";

        private static FairyLastChance running;

        /// <summary>She's on her way or here: the player waits for her. Never longer than it should (Limit).</summary>
        public static bool IsShowing => running != null && running.showing && running.lasted < running.Limit;

        /// <summary>What's happening now (for tests).</summary>
        public static string Step => running != null ? running.step : "";

        /// <summary>The Fairy who came (for tests).</summary>
        public static GameObject Her => running != null ? running.fairy : null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            running = null;
            ForceNext = null;
            LastNo = "";
        }

        /// <summary>The player would be out now. True: she comes (Begin). Uses up this fight's one chance either way.</summary>
        public static bool Offer()
        {
            LastNo = WhyNot() ?? "";
            if (LastNo != "") return false;
            bool comes = ForceNext ?? Random.value < FairyLastChanceSettings.Instance.chance;
            ForceNext = null;
            Checkpoints.SpendLastChance(comes);
            Debug.Log("[Fairy] The last chance of this fight: " + (comes ? "she comes." : "she doesn't come."));
            return comes;
        }

        // Why she can't come now, or null.
        private static string WhyNot()
        {
            if (!FairyLastChanceSettings.Instance.on) return "switched off";
            if (Game.Bonus.Practice.On || Game.Adventure.FreePlay.On || Game.Dreamland.DreamSession.IsAway) return "not the story's own fight";
            if (!Unlocks.Has(StoryStart.BossBeaten)) return "she isn't free yet";
            if (Checkpoints.FairyChance != Checkpoints.LastChance.Unused) return "asked already in this fight";
            if (!Checkpoints.AtBoss || GameStages.ActiveState() != BossState) return "not the boss fight";
            bool giant = false;
            foreach (var boss in FindObjectsByType<PumpkinBossBrain>(FindObjectsSortMode.None))
            {
                if (boss.IsDying || boss.HealthShare <= 0f) return "the giant is beaten";
                giant = true;
            }
            return giant ? null : "no giant here";
        }

        /// <summary>A giant that isn't beaten is here (it can fall in the same moment as the player).</summary>
        public static bool GiantStands
        {
            get
            {
                foreach (var boss in FindObjectsByType<PumpkinBossBrain>(FindObjectsSortMode.None))
                    if (!boss.IsDying && boss.HealthShare > 0f) return true;
                return false;
            }
        }

        /// <summary>She comes (after Offer said so). Is Showing is false again once the player may get up.</summary>
        public static void Begin()
        {
            Cancel();
            running = new GameObject("Fairy Last Chance").AddComponent<FairyLastChance>();
        }

        /// <summary>Called off: she's gone at once.</summary>
        public static void Cancel()
        {
            if (running != null) Destroy(running.gameObject);
            running = null;
        }

        private FairyLastChanceSettings settings;
        private string step = "";
        private bool showing = true;
        private float lasted;
        private GameObject fairy;
        private StoryFairyActs acts;
        private FairyDust dust;
        private Transform head;
        private Vector3 way;
        private Vector3 headOff = Vector3.up * 1f;
        private int posed;
        private float come;

        // The fall she waits for, her second, and a little more.
        private float Limit => settings.showSeconds + 2.5f;

        private void Awake() => settings = FairyLastChanceSettings.Instance;

        private void Start() => StartCoroutine(Show());

        private void OnDisable() => showing = false;

        private void OnDestroy()
        {
            if (fairy != null) Destroy(fairy);
            if (running == this) running = null;
        }

        private void Update()
        {
            if (!Game.Menus.PauseMenu.IsPaused) lasted += Time.unscaledDeltaTime;
            // Her show broke somewhere: the player gets up all the same (Is Showing), and she doesn't stay behind.
            if (showing && lasted >= Limit) Cancel();
        }

        private IEnumerator Show()
        {
            // The player is falling: it stops part way (right where it is after the coins, which took longer).
            step = "falling";
            var fall = FindAnyObjectByType<DeathCameraFall>();
            if (fall != null)
            {
                if (fall.IsDown && fall.Progress >= settings.fallShare) fall.StopHere();
                else fall.StopPartWay(settings.fallShare);
            }
            for (float t = 0f; fall != null && !fall.IsHolding && t < 1.5f; t += Time.unscaledDeltaTime) yield return null;
            var fade = HeadsetFade.Find();
            if (fade != null) fade.FadeTo(Mathf.Min(fade.Alpha, settings.dark), 0.15f);

            step = "here";
            head = Camera.main != null ? Camera.main.transform : null;
            if (head != null)
            {
                way = ClearWay();
                var ending = StoryEndingSettings.Instance;
                if (ending.dustMaterial != null) dust = FairyDust.Make(transform, ending.dustMaterial, ending.dustColour);
                fairy = StoryEnding.MakeFree(settings.fairy, "Fairy(Last Chance)", At(0f) - headOff, Quaternion.LookRotation(-way, Vector3.up), false);
                acts = fairy != null ? fairy.GetComponent<StoryFairyActs>() : null;
                if (acts != null) acts.PlayState(settings.state, 0f);
                yield return null;
                yield return null;
                if (acts != null) acts.FlashHere(settings.flash);
                Puff();
            }

            for (float t = 0f; t < settings.showSeconds;)
            {
                if (Game.Menus.PauseMenu.IsPaused) { yield return null; continue; }
                t += Time.unscaledDeltaTime;
                come = Mathf.Clamp01(t / settings.showSeconds);
                Light(Time.unscaledDeltaTime);
                yield return null;
            }

            // Her light is in: she's gone in her flash, the giant reels, and the player gets up.
            step = "gone";
            foreach (var boss in FindObjectsByType<PumpkinBossBrain>(FindObjectsSortMode.None)) boss.RecoilFromLight(settings.recoilSeconds);
            Puff();
            if (acts != null) acts.Teleport(settings.flash);
            showing = false;
            Destroy(gameObject, 1.5f);
        }

        // Her dust flies out where she is.
        private void Puff()
        {
            if (dust != null && fairy != null) dust.Burst(fairy.transform.position + headOff - Vector3.up * 0.12f, settings.puff, 0.9f);
        }

        // Where her head is, this far into her coming (0..1): in front of the player's face, gliding in.
        private Vector3 At(float k)
        {
            float far = Mathf.Lerp(settings.from, settings.to, Mathf.SmoothStep(0f, 1f, k));
            return head.position + way * far + Vector3.down * settings.underEyes;
        }

        private Vector3 Chest => head.position + Vector3.down * 0.25f + way * 0.05f;

        // (After her own acts have turned her: she leans in with her arms out.)
        private void LateUpdate()
        {
            if (fairy == null || head == null || !showing) return;
            float lean = settings.lean * Mathf.SmoothStep(0f, 1f, come * 1.6f);
            fairy.transform.rotation = Quaternion.LookRotation(-way, Vector3.up) * Quaternion.Euler(lean, 0f, 0f);
            // Her animation flies her off her root, so she hangs by her head: that's where it is in this very pose. Eased
            // after the first frames, so her own bobbing stays.
            if (acts != null && acts.Head != null)
            {
                var off = acts.Head.position - fairy.transform.position;
                headOff = posed++ < 3 ? off : Vector3.Lerp(headOff, off, 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime));
            }
            fairy.transform.position = At(come) - headOff;
        }

        // Two wisps of her light, winding from her hands into the player's chest.
        private void Light(float dt)
        {
            if (dust == null || head == null || dt <= 0f) return;
            float k = Mathf.InverseLerp(0.2f, 0.95f, come);
            if (k <= 0f) return;
            // (Her hands: under her head, held out to the player.)
            var from = At(come) - Vector3.up * 0.14f - way * 0.08f;
            var line = Chest - from;
            var side = Vector3.Cross(Vector3.up, way);
            for (int i = 0; i < 2; i++)
            {
                float along = Mathf.Repeat(k * 2.2f + i / 2f, 1f);
                float a = (along * 1.25f + i / 2f) * Mathf.PI * 2f, r = 0.11f * Mathf.Sin(along * Mathf.PI);
                dust.Wisp(from + line * along + side * (Mathf.Cos(a) * r) + Vector3.up * (Mathf.Sin(a) * r), line.normalized, settings.wisps, dt);
            }
        }

        // Straight in front of the player, or a little to a side when the giant (or a wall) stands right there.
        private Vector3 ClearWay()
        {
            var forward = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.0001f) forward = Vector3.ProjectOnPlane(head.up, Vector3.up);
            forward = forward.sqrMagnitude < 0.0001f ? Vector3.forward : forward.normalized;
            foreach (float turn in new[] { 0f, 25f, -25f, 45f, -45f })
            {
                var dir = Quaternion.Euler(0f, turn, 0f) * forward;
                var a = head.position + dir * settings.to + Vector3.down * settings.underEyes;
                var b = head.position + dir * settings.from + Vector3.down * settings.underEyes;
                bool free = true;
                foreach (var thing in Physics.OverlapCapsule(a, b, 0.2f, ~0, QueryTriggerInteraction.Ignore))
                    if (thing.transform.root != head.root) { free = false; break; }
                if (free) return dir;
            }
            return forward;
        }
    }
}
