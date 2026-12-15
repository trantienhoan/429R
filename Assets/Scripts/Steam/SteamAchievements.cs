#if STEAMWORKS_NET && (UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX || UNITY_STANDALONE_OSX)
#define STEAM_BUILD
#endif
using UnityEngine;
#if STEAM_BUILD
using Steamworks;
#endif

namespace Game.Steam
{
    /// <summary>
    /// Unlocks Steam achievements and adds to Steam stats. Where Steam isn't running (the Quest build, or the Editor
    /// with Steam closed) it does nothing, so it's safe to call from anywhere. Achievements and stats must first be
    /// created and published on the Steamworks site; the names used here are their API names.
    /// FSMs use the actions in PlayMaker's "Steam" category.
    /// </summary>
    public static class SteamAchievements
    {
        /// <summary>True when Steam is running and achievements can be unlocked.</summary>
        public static bool IsAvailable
        {
            get
            {
#if STEAM_BUILD
                return SteamBootstrap.Initialized;
#else
                return false;
#endif
            }
        }

        /// <summary>
        /// Unlocks an achievement and uploads it at once, so Steam's popup shows straight away.
        /// Returns false if Steam isn't running or there's no achievement with that API name.
        /// </summary>
        public static bool Unlock(string apiName)
        {
            // The free demo has no achievements (Valve's advice): the full game gives them.
            if (DemoBuild.IsDemo) return false;
#if STEAM_BUILD
            if (!SteamBootstrap.Initialized || string.IsNullOrEmpty(apiName)) return false;
            if (SteamUserStats.GetAchievement(apiName, out bool unlocked) && unlocked) return true;

            if (!SteamUserStats.SetAchievement(apiName))
            {
                if (Warned.Add(apiName)) Debug.LogWarning($"[Steam] There's no achievement called '{apiName}'. Check its API name on the Steamworks site and that the change is published.");
                return false;
            }
            Store();
            Debug.Log($"[Steam] Achievement unlocked: {apiName}");
            return true;
#else
            return false;
#endif
        }

        /// <summary>
        /// Adds to an integer stat, e.g. +1 per bug squashed. An achievement that uses the stat as its progress unlocks
        /// by itself when the stat reaches its target. Stats upload every few seconds and when the game closes.
        /// </summary>
        public static bool AddToStat(string apiName, int amount)
        {
            if (DemoBuild.IsDemo) return false;
#if STEAM_BUILD
            if (!SteamBootstrap.Initialized || string.IsNullOrEmpty(apiName)) return false;

            if (!SteamUserStats.GetStat(apiName, out int value))
            {
                if (Warned.Add(apiName)) Debug.LogWarning($"[Steam] There's no stat called '{apiName}'. Check its API name on the Steamworks site, that it's an INT stat set by the client, and that the change is published.");
                return false;
            }
            if (!SteamUserStats.SetStat(apiName, value + amount)) return false;

            statsChanged = true;
            return true;
#else
            return false;
#endif
        }

        /// <summary>
        /// Shows Steam's "progress" popup for an achievement not unlocked yet ("Bug Smasher 200 / 500"). It only shows:
        /// the count itself is a stat (Add To Stat). False without Steam, once it's unlocked, or at or past the target.
        /// </summary>
        public static bool ShowProgress(string apiName, int current, int target)
        {
            if (DemoBuild.IsDemo) return false;
#if STEAM_BUILD
            if (!SteamBootstrap.Initialized || string.IsNullOrEmpty(apiName) || current <= 0 || current >= target) return false;
            if (!SteamUserStats.GetAchievement(apiName, out bool unlocked) || unlocked) return false;
            return SteamUserStats.IndicateAchievementProgress(apiName, (uint)current, (uint)target);
#else
            return false;
#endif
        }

        /// <summary>
        /// For testing: takes back every achievement and sets every stat to 0 for the Steam account playing right now
        /// (only this game's, and only that account's). Returns false without Steam.
        /// </summary>
        public static bool ResetAll()
        {
#if STEAM_BUILD
            if (!SteamBootstrap.Initialized) return false;
            bool done = SteamUserStats.ResetAllStats(true);
            SteamUserStats.StoreStats();
            Debug.Log(done ? "[Steam] All achievements taken back and all stats set to 0 for this account." : "[Steam] Couldn't reset the stats and achievements.");
            return done;
#else
            return false;
#endif
        }

        /// <summary>
        /// Raises an integer stat to at least this value (a best: the highest level, the best runner score). Never
        /// lowers it. False without Steam or if there's no stat with that API name.
        /// </summary>
        public static bool RaiseStat(string apiName, int value)
        {
            if (DemoBuild.IsDemo) return false;
#if STEAM_BUILD
            if (!SteamBootstrap.Initialized || string.IsNullOrEmpty(apiName)) return false;
            if (!SteamUserStats.GetStat(apiName, out int now))
            {
                if (Warned.Add(apiName)) Debug.LogWarning($"[Steam] There's no stat called '{apiName}'. Check its API name on the Steamworks site, that it's an INT stat set by the client, and that the change is published.");
                return false;
            }
            if (value <= now) return true;
            if (!SteamUserStats.SetStat(apiName, value)) return false;
            statsChanged = true;
            return true;
#else
            return false;
#endif
        }

        /// <summary>True when this Steam account already has the achievement (false without Steam).</summary>
        public static bool IsUnlocked(string apiName)
        {
#if STEAM_BUILD
            if (!SteamBootstrap.Initialized || string.IsNullOrEmpty(apiName)) return false;
            return SteamUserStats.GetAchievement(apiName, out bool unlocked) && unlocked;
#else
            return false;
#endif
        }

        /// <summary>An integer stat's value now (0 without Steam, or if there's no stat with that API name).</summary>
        public static int GetStat(string apiName)
        {
#if STEAM_BUILD
            if (!SteamBootstrap.Initialized || string.IsNullOrEmpty(apiName)) return 0;
            return SteamUserStats.GetStat(apiName, out int value) ? value : 0;
#else
            return 0;
#endif
        }

#if STEAM_BUILD
        // Steam limits how often stats may be uploaded, so changes are gathered and sent at most this often.
        private const float StoreInterval = 5f;

        private static bool statsChanged;
        private static float nextStore;

        // Names Steam didn't know (not made or not published on Steamworks yet): warned about once each, not every call.
        private static readonly System.Collections.Generic.HashSet<string> Warned = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            statsChanged = false;
            nextStore = 0f;
            Warned.Clear();
        }

        /// <summary>Called by SteamBootstrap every frame: uploads changed stats when it's time.</summary>
        internal static void Tick()
        {
            if (statsChanged && Time.unscaledTime >= nextStore) Store();
        }

        /// <summary>Called by SteamBootstrap as the game closes, so no stat change is lost.</summary>
        internal static void StoreIfChanged()
        {
            if (statsChanged) Store();
        }

        private static void Store()
        {
            statsChanged = false;
            nextStore = Time.unscaledTime + StoreInterval;
            SteamUserStats.StoreStats();
        }
#endif
    }
}
