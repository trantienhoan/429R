using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// A death that costs nothing (user 2026-12-01, the back road runner: "Caught = Dies, just show Heehee like normal
    /// death ... restart game, no losing anything ... no revive here"). While it is on, the PlayerDeath FSM's
    /// Inventory Remove All keeps the Wraps, and Try Revive throws no lucky coins, uses up no revive and keeps the
    /// boongs' leftover buffs: the death goes straight to the game over (HEE HEE) and the run starts again.
    /// Begin it right before killing the player. It ends once Try Revive has used it, or after Lasts seconds.
    /// </summary>
    public static class DeathWithoutLoss
    {
        // Long enough for the death to reach Try Revive (a kill can wait for a push or a fade to end first).
        private const float Lasts = 20f;

        private static float until = -1f;

        /// <summary>What asked for it (for logs and tests), or null.</summary>
        public static string Why { get; private set; }

        /// <summary>True while the next death costs nothing.</summary>
        public static bool On => until >= 0f && Time.unscaledTime <= until;

        /// <summary>The next death (within Lasts seconds) costs nothing and gives no revive.</summary>
        public static void Begin(string why)
        {
            until = Time.unscaledTime + Lasts;
            Why = why;
        }

        /// <summary>Deaths cost as usual again.</summary>
        public static void End()
        {
            until = -1f;
            Why = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => End();
    }
}
