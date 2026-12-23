using System.Collections.Generic;
using UnityEngine;

namespace Game.Bonus
{
    /// <summary>
    /// A special stage practised outside the campaign (docs/429-Special-Stages.md P2; Stage Practice, in the Editor only so
    /// far: in a build this is never on). While it's on, nothing the player earns or loses is written: the inventory, EXP,
    /// candy points, unlocks, the health cap, achievements and their stats, the scoreboards, the seed pieces, the tutorials
    /// seen and the save file ask here first.
    /// </summary>
    public static class Practice
    {
        /// <summary>A practice stage is on (from the fade out to the player's return).</summary>
        public static bool On { get; private set; }

        /// <summary>A practice stage changed something in the campaign: no saving any more until the save is read again.</summary>
        public static string Broken { get; private set; }

        /// <summary>The save file isn't written now.</summary>
        public static bool HoldsSaves => On || Broken != null;

        /// <summary>Candies eaten this practice (they went nowhere).</summary>
        public static int Candies { get; private set; }

        /// <summary>What was asked to be written and wasn't, this practice: how many times each.</summary>
        public static readonly Dictionary<string, int> Refused = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            On = false;
            Broken = null;
            Candies = 0;
            Refused.Clear();
        }

        /// <summary>True while practising: don't write it.</summary>
        public static bool Refuse(string what)
        {
            if (!On) return false;
            Refused.TryGetValue(what, out int n);
            Refused[what] = n + 1;
            return true;
        }

        /// <summary>A candy eaten in practice: it counts as taken, and goes nowhere.</summary>
        public static int Candy(int amount)
        {
            Candies += amount;
            Refuse("candy");
            return amount;
        }

        internal static void Begin()
        {
            On = true;
            Candies = 0;
            Refused.Clear();
        }

        internal static void End() => On = false;

        internal static void Break(string why) => Broken = why;
    }
}
