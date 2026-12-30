using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// Lets the next hit on the player do only a share of its damage, e.g. half for a bite blocked by a bare fist (Spider
    /// Brain: Fist Block Share), or more than all of it, e.g. 1.3 for a chaos pumpkin boss's blow (Pumpkin Boss Brain:
    /// Chaos Damage). The PlayerHealth FSM's damage (Float Subtract Random with Player Toughness ticked) uses it up, on top
    /// of Toughness. Kept for a moment only: the damage event reaches the PlayerHealth FSM a frame or so later.
    /// </summary>
    public static class PlayerDamageShare
    {
        private const float KeepSeconds = 0.5f;
        // At most ten times the damage (a chaos boss asks for 1.3; a cockroach's bite that gets through half of a big
        // Toughness asks for up to about x8: Spider Brain's Toughness Pierce, 2026-12-04).
        private const float MostShare = 10f;
        private static float share = 1f;
        private static float ofLevel = 1f;
        private static float until = -1f;
        private static float exact = -1f, exactUntil = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            share = 1f;
            until = -1f;
            exact = exactUntil = -1f;
        }

        /// <summary>
        /// The next hit on the player (within a moment) does this much instead of its own roll, before Toughness, the guard,
        /// the Bubble and the armor: a share of their health, e.g. the giant snowman's ice.
        /// </summary>
        public static void Exactly(float amount)
        {
            exact = Mathf.Max(0f, amount);
            exactUntil = Time.time + KeepSeconds;
        }

        /// <summary>The amount asked for the hit landing now, if there is one; it's used up (and so it is if nobody took it).</summary>
        public static bool TakeExactly(out float amount)
        {
            amount = exact;
            bool asked = exact >= 0f && Time.time <= exactUntil;
            exact = exactUntil = -1f;
            return asked;
        }

        /// <summary>The next hit on the player (within a moment) does this share of its damage (0.5 = half, 1.3 = 30% more).</summary>
        /// <paramref name="levelPart"/>: the part of it that a run after a victory adds (1.15 at Defence III; 1: none).
        public static void Next(float value, float levelPart = 1f)
        {
            share = Mathf.Clamp(value, 0f, MostShare);
            ofLevel = Mathf.Max(1f, levelPart);
            until = Time.time + KeepSeconds;
        }

        /// <summary>The share for the hit landing now (1 = all of it); it's used up.</summary>
        public static float Take() => Take(out _);

        public static float Take(out float levelPart)
        {
            levelPart = 1f;
            if (Time.time > until) return 1f;
            until = -1f;
            levelPart = ofLevel;
            return share;
        }
    }
}
