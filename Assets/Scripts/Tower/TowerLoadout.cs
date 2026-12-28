using System;
using System.Collections.Generic;
using Game.Adventure;

namespace Game.Tower
{
    /// <summary>What the player takes up the tower: remembered for each save slot, and only what they may have now.</summary>
    public static class TowerLoadout
    {
        private const string Key = TowerSettings.Id + " weapon", ElementKey = TowerSettings.Id + " element";

        /// <summary>The weapons that can be picked: the Knight's Arsenal only once it's won.</summary>
        public static List<string> Legal()
        {
            var all = new List<string> { TowerWeapon.Bow, TowerWeapon.Hammer };
            if (Adventure.Arsenal.Open) all.Add(TowerWeapon.Arsenal);
            return all;
        }

        /// <summary>The last one, if it may still be had; else the bow.</summary>
        public static string Now
        {
            get
            {
                string last = FreePlayBests.Setting(Key);
                return Legal().Contains(last) ? last : TowerWeapon.Bow;
            }
            set => FreePlayBests.Setting(Key, value);
        }

        public static void Next(string after)
        {
            var all = Legal();
            Now = all[(all.IndexOf(after) + 1) % all.Count];
        }

        /// <summary>The element the bow starts with.</summary>
        public static TowerElement Element
        {
            get => Enum.TryParse(FreePlayBests.Setting(ElementKey), out TowerElement e) && Array.IndexOf(TowerSkills.Real, e) >= 0 ? e : TowerSkills.Real[0];
            set => FreePlayBests.Setting(ElementKey, value.ToString());
        }
    }
}
