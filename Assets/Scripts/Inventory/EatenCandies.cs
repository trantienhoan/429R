using System;
using Game.Adventure;
using Game.Leveling;
using UnityEngine;

namespace Game.Inventory
{
    /// <summary>
    /// Which stat sweets the player has eaten this run (plan/game/429-Roach-Wings-and-Candy-Power.md, 2026-12-30). Eat Candy
    /// Buff tells it about every sweet that was really eaten, also at full health or with a stat that is full already, so it's
    /// a count of sweets and not of stat points. The numbers are the run's own and saved with it (Adventure Run); nothing in
    /// the fight reads them, only the palm power's colour (Palm Colours).
    /// Not counted: a practice stage, Free Play, Dreamland, and candies that are no longer in the game (3 and 6).
    /// </summary>
    public static class EatenCandies
    {
        /// <summary>One was eaten and counted: its number (Candy_N).</summary>
        public static event Action<int> Eaten;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Eaten = null;

        public static int Of(int kind) => AdventureRun.SweetsEaten(kind);

        /// <summary>The candy (its object) was just eaten for this stat. False: it doesn't count, or it had been counted.</summary>
        public static bool Ate(Stat stat, GameObject candy)
        {
            int kind = KindOf(stat, candy);
            if (kind == 0 || Outside || !Once(candy) || !AdventureRun.AddSweet(kind)) return false;
            Eaten?.Invoke(kind);
            return true;
        }

        /// <summary>Not in the Adventure now: nothing eaten here belongs to the run.</summary>
        public static bool Outside => Game.Bonus.Practice.On || FreePlay.On || Game.Dreamland.DreamSession.IsAway;

        // A kind gives its own stat; a retired candy gives Toughness as well, so it's told by its name.
        private static int KindOf(Stat stat, GameObject candy)
        {
            if (candy != null)
                foreach (int gone in CandyKinds.Retired)
                    if (candy.name.StartsWith("Candy_" + gone, StringComparison.Ordinal)) return 0;
            foreach (int kind in CandyKinds.Numbers) if (CandyKinds.StatOf(kind) == stat) return kind;
            return 0;
        }

        // Two mouth touches in one bite count once; one put away and brought out again is a new one.
        private static bool Once(GameObject candy)
        {
            if (candy == null) return true;
            if (!candy.TryGetComponent<EatenMark>(out var mark)) mark = candy.AddComponent<EatenMark>();
            if (mark.Eaten) return false;
            mark.Eaten = true;
            return true;
        }

        private class EatenMark : MonoBehaviour
        {
            public bool Eaten { get; set; }

            private void OnDisable() => Eaten = false;
        }
    }
}
