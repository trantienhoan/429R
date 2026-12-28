using System;
using System.Linq;
using Game.Themes;
using UnityEngine;

namespace Game.Audio
{
    /// <summary>
    /// A theme's own songs (user, 2026-12-26: "now put in the Christmas soundtrack"; plan/music/Christmas-Vol1/README.md,
    /// docs/429-christmas-music-progress.md). Resources/Christmas Music:
    /// - Instead: a radio's or a fight's playlist, and the one that plays in its place. The everyday playlists and the prefabs
    ///   stay as they are.
    /// - Places: songs where the everyday game has none (Season Places plays them): the start rooftop and the start menu, the
    ///   last boss, the back road, the winter games at the gates.
    /// Only while the game is in that theme and On is ticked; an empty slot, or a playlist without a song, leaves that place as
    /// it is every day. Songs, their order and loudness are in the playlists (Assets/Data/Music/Christmas).
    /// </summary>
    [CreateAssetMenu(menuName = "429 Game/Season Music", fileName = "New Season Music")]
    public class SeasonMusic : ScriptableObject
    {
        public const string ResourcePath = "Christmas Music";

        [Serializable]
        public class Swap
        {
            [Tooltip("The playlist the radio or the fight has.")]
            public MusicPlaylist everyday;
            [Tooltip("What it plays in this theme.")]
            public MusicPlaylist season;
        }

        [Tooltip("Off: the everyday songs, and silence where there was silence. The whole way back.")]
        public bool on = true;
        [Tooltip("The theme these songs belong to (Theme State).")]
        public string theme = ThemeState.Christmas;

        [Header("Radios and fights")]
        public Swap[] instead = Array.Empty<Swap>();
        [Tooltip("The bee swarm's songs (-EnemyManager 4, Fight Music): the next one each time.")]
        public MusicPlaylist beeSwarm;

        [Header("Places")]
        [Tooltip("The start rooftop once it's light, and the start menu. It goes on where it was after a game.")]
        public MusicPlaylist rooftop;
        [Tooltip("The last fight, from the boss's coming till he falls.")]
        public MusicPlaylist lastBoss;
        [Tooltip("The back road, from the giant's drop till the catch.")]
        public MusicPlaylist backRoad;
        [Tooltip("Archery, the Infinity Hammer and Snow Bowling.")]
        public MusicPlaylist winterGames;

        private static SeasonMusic shared;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => shared = null;

        /// <summary>The songs of the theme the game is in now; null when it has none, or they're off.</summary>
        public static SeasonMusic Now
        {
            get
            {
                if (shared == null) shared = Resources.Load<SeasonMusic>(ResourcePath);
                return shared != null && shared.on && ThemeState.Is(shared.theme) ? shared : null;
            }
        }

        /// <summary>What a radio or a fight plays now: the season's playlist in its place, or its own.</summary>
        public static MusicPlaylist For(MusicPlaylist everyday)
        {
            var now = Now;
            if (now == null || everyday == null) return everyday;
            foreach (var swap in now.instead)
                if (swap != null && swap.everyday == everyday && Sings(swap.season)) return swap.season;
            return everyday;
        }

        /// <summary>The bee swarm's songs now; null: its own.</summary>
        public static MusicPlaylist Swarm => Now is { } now && Sings(now.beeSwarm) ? now.beeSwarm : null;

        /// <summary>There's a song in it.</summary>
        public static bool Sings(MusicPlaylist list) => list != null && list.songs != null && list.songs.Any(s => s != null);
    }
}
