using UnityEngine;

namespace Game.Story
{
    /// <summary>
    /// The strength the Fairy leaves behind when she gets the player up in the last boss fight (Fairy Last Chance; plan
    /// 2026-12-30): the player's attacks do Boost Times the damage for Boost Seconds, from the moment they have their view
    /// and hands back. Once a fight.
    /// - One of these belongs to one boss fight: made when she saved the player (Try Revive), not running yet; started once
    ///   by Player Revive (On Fairy Control Returned); dropped with the fight (Drop): the next death, the giant beaten,
    ///   another save slot, a new run, the scene closing. A coin's clover never makes one. Nothing of it is saved.
    /// - Its clock is Time.time, which stands still while the game is paused.
    /// - Where a hit's damage is settled asks On (Enemy Hit Damage, Blast), once, just before the last rounding. The hits
    ///   themselves (a weapon's Damage, a blast's, a shot's) are never changed, so nothing counts it twice.
    /// - A hit of 1 (a bare fist, an air blade) stays 1 when it's rounded, so its share is saved up instead (Small Hit; GPT's
    ///   second pass, 2026-12-30): 0.35 a hit, and every whole point goes on top of the hit that fills it. It's the same hit,
    ///   only a point deeper: no second hit, stun, sound or buzz. Forgotten when the boost ends and with the fight.
    /// Numbers: Assets/Resources/Fairy Last Chance.asset.
    /// </summary>
    public sealed class FairyBoost
    {
        /// <summary>This fight's, or null (she hasn't saved anyone in it).</summary>
        public static FairyBoost Current { get; private set; }

        private readonly float times, seconds;
        private bool used, running;
        private float from;
        // Small hits: what they have saved up, in hundredths of a point, and on whom.
        private Object smallOn;
        private int saved;

        public FairyBoost(float times, float seconds)
        {
            this.times = Mathf.Max(1f, times);
            this.seconds = Mathf.Max(0f, seconds);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        /// <summary>She saved the player: this fight's boost is ready, and starts when they have control again.</summary>
        public static void Ready(FairyLastChanceSettings settings)
        {
            Drop();
            Current = new FairyBoost(settings.boostTimes, settings.boostSeconds);
        }

        /// <summary>The fight is over, or the player died again: called off and forgotten.</summary>
        public static void Drop()
        {
            Current?.Cancel();
            Current = null;
        }

        /// <summary>The player has their view and hands back (Now: Time.time). Only the first call counts.</summary>
        public void OnFairyControlReturned(float now)
        {
            if (used) return;
            used = running = true;
            from = now;
        }

        /// <summary>What the player's damage is multiplied by at this moment (Time.time): 1 before and after it.</summary>
        public float MultiplierAt(float now) => running && now - from < seconds - 0.001f ? times : 1f;

        /// <summary>
        /// A hit of 1 that the boost can't make bigger landed on this one, now (Time.time): the extra point it's due, 1 or 0.
        /// Whole hundredths, so nothing drifts: at 1.35 times, 3 hits do 4, 10 do 13 and 20 do 27.
        /// </summary>
        public float SmallHitAt(float now, Object target)
        {
            float times = MultiplierAt(now);
            if (times <= 1f || target == null || target != smallOn) saved = 0;
            smallOn = target;
            if (times <= 1f || target == null) return 0f;
            saved += Mathf.RoundToInt((times - 1f) * 100f);
            if (saved < 100) return 0f;
            saved -= 100;
            return 1f;
        }

        /// <summary>Off for good (it can't be started again).</summary>
        public void Cancel()
        {
            used = true;
            running = false;
            smallOn = null;
            saved = 0;
        }

        /// <summary>This much damage of the player's, now. Not rounded: the caller rounds, once.</summary>
        public static float On(float damage) => Current != null ? damage * Current.MultiplierAt(Time.time) : damage;

        /// <summary>The extra point for a hit of 1 of the player's on this one, now (Small Hit At): 0 without a boost.</summary>
        public static float SmallHit(Object target) => Current != null ? Current.SmallHitAt(Time.time, target) : 0f;
    }
}
