using Game.Inventory;
using Game.Saving;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Combat
{
    /// <summary>
    /// Seed Power (user 2026-12-04: "the more pieces of the seed Player obtains will increase the beam output, damage of
    /// drawn thing that hit by punch also. That damage will be kept until the Player dies or the game be restarted", then
    /// "a death only count when heehee show up"): the pieces of the seed picked up since the last HEE HEE (the game over
    /// picture; a revive never shows it, so a revive keeps the power). Spending pieces at the rooftop seal doesn't lower
    /// it. A slot goes on with what it had at its checkpoint (user, 2026-12-24; Run Seed Pieces keeps it in the save, the
    /// shorter Adventure on), given back quietly; a new run, a game over, Re-Dream and Reset start again at 0.
    /// - Level = Pieces up to Fairy Hands Settings' Seed Power Cap; FairyBeam (reach, width, seconds, damage) and
    ///   FairyShape (damage) read it, FairyBeamGlow shows one gold ring per piece round the charging ball.
    /// - Losing it (user: "make the seed loss at heehee flashier too"): the lost pieces' rings shatter (Seed Loss) on the
    ///   game over's black right after the HEE HEE (while dying, the death look turns every colour grey).
    /// - Picking a piece up flashes both palms (Seed Flash: flash, star, shockwave, sparkles, the Seed Power's rings
    ///   whirling in) with a sparkle a little higher for every piece.
    /// Made by itself (one, kept across scene loads); nothing to set up.
    /// </summary>
    public class SeedPower : MonoBehaviour
    {
        private static SeedPower instance;
        private static int pieces;
        // The Seed Power the HEE HEE took, shown on the black that follows it.
        private static int lostLevel;
        private static float lostAt = -100f;

        private PlayerInventory watched;
        private AudioSource speaker;

        /// <summary>Seed pieces picked up since the last HEE HEE (or since the game started), all of them.</summary>
        public static int Pieces => pieces;

        /// <summary>The Seed Power that counts: Pieces, up to the settings' Seed Power Cap.</summary>
        public static int Level => Mathf.Min(pieces, FairyHandsSettings.Instance.SeedPowerCap);

        /// <summary>When it last went up (Time.time).</summary>
        public static float GainedAt { get; private set; } = -10f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            pieces = 0;
            lostLevel = 0;
            lostAt = -100f;
            GainedAt = -10f;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Make()
        {
            if (instance != null) return;
            var go = new GameObject("Seed_Power");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<SeedPower>();
        }

        /// <summary>More Seed Power (a piece picked up; also for tests): both hands flash.</summary>
        public static void Add(int amount = 1)
        {
            if (amount <= 0) return;
            int before = Level;
            pieces += amount;
            GainedAt = Time.time;
            Flash(Level - before);
        }

        /// <summary>All Seed Power gone (the HEE HEE, a restart; also for tests).</summary>
        public static void Lose() => pieces = 0;

        private void OnEnable()
        {
            Game.Menus.GameOverHold.Shown += HeeHee;
            Game.Menus.GameOverHold.Blacked += Blacked;
            SceneManager.sceneLoaded += Loaded;
            Checkpoints.Resumed += GoesOn;
        }

        private void OnDisable()
        {
            Game.Menus.GameOverHold.Shown -= HeeHee;
            Game.Menus.GameOverHold.Blacked -= Blacked;
            SceneManager.sceneLoaded -= Loaded;
            Checkpoints.Resumed -= GoesOn;
            Watch(null);
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        // The inventory comes and goes with the scene: follow the one there is.
        private void Update()
        {
            var inventory = PlayerInventory.Instance;
            if (inventory != watched) Watch(inventory);
        }

        private void Watch(PlayerInventory inventory)
        {
            if (watched != null) watched.Added -= Picked;
            watched = inventory;
            if (watched != null) watched.Added += Picked;
        }

        // Only pickups (Add), never a save being loaded.
        private static void Picked(ItemDefinition item, int amount)
        {
            var seeds = Game.Story.StorySeedSettings.Instance;
            if (seeds == null || item == null || item != seeds.PieceItem) return;
            Add(amount);
        }

        // The HEE HEE: the power is gone now; its loss shows on the black that follows.
        private static void HeeHee()
        {
            lostLevel = Level;
            lostAt = Time.unscaledTime;
            Lose();
        }

        private static void Blacked()
        {
            int lost = lostLevel;
            lostLevel = 0;
            if (lost > 0 && Time.unscaledTime - lostAt < 20f) SeedLoss.Play(FairyHandsSettings.Instance.SeedLoss, lost);
        }

        // The scene loads again (Re-Dream, Reset, Get a Rest, another slot): nothing until a slot goes on.
        private static void Loaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            Lose();
            lostLevel = 0;
        }

        // The slot goes on from its checkpoint: the Seed Power it had there, with no flash (nothing was picked up). At the very
        // start it's 0.
        private static void GoesOn()
        {
            if (Game.Adventure.AdventureSettings.On) pieces = RunSeedPieces.Power;
        }

        // Both palms flash with a sparkle: the power has gone up ('fresh' = how many rings are new; 0 past the cap).
        private static void Flash(int fresh)
        {
            var settings = FairyHandsSettings.Instance;
            Vector3 middle = Vector3.zero;
            int count = 0;
            foreach (var hand in FairyHand.All)
            {
                if (hand == null || !hand.isActiveAndEnabled) continue;
                if (settings.SeedFlash != null) SeedFlash.Play(settings.SeedFlash, hand, Level, fresh);
                else if (settings.Burst != null) EffectPool.Play(settings.Burst, hand.PalmPoint, 0.7f);
                middle += hand.PalmPoint;
                count++;
            }
            if (settings.SeedSound == null) return;
            var at = count > 0 ? middle / count : Camera.main != null ? Camera.main.transform.position : Vector3.zero;
            if (instance == null)
            {
                AudioSource.PlayClipAtPoint(settings.SeedSound, at, settings.SeedVolume);
                return;
            }
            // A little higher for every piece of Seed Power.
            if (instance.speaker == null)
            {
                instance.speaker = instance.gameObject.AddComponent<AudioSource>();
                instance.speaker.playOnAwake = false;
                instance.speaker.spatialBlend = 1f;
                instance.speaker.dopplerLevel = 0f;
                instance.speaker.minDistance = 1f;
                instance.speaker.maxDistance = 20f;
            }
            instance.transform.position = at;
            instance.speaker.pitch = 1f + 0.06f * Level;
            instance.speaker.PlayOneShot(settings.SeedSound, settings.SeedVolume);
        }
    }
}
