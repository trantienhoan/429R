using System.Collections.Generic;
using UnityEngine;

namespace Game.Audio
{
    /// <summary>
    /// Plays a Music Playlist, one song after another, while it's on: it stops when switched off or destroyed (a radio
    /// breaking, a fight's EnemyManager switched off). It plays on its own speaker (a child), so FSM Audio Play / Audio
    /// Stop actions on this object (hit sounds) can't change the music.
    /// - Punch To Skip (the radios): a punch or a tap with a fist, or a flying punch, skips to the next song.
    /// - Done Bool (the fights): once that FSM bool is true (the mini boss is down), no new song starts; the one
    ///   playing finishes.
    /// One song at a time (user, 2026-12-26; docs/429-music-cleanup-progress.md): a fight's playlist silences the radio
    /// before its first note, and a game with a song of its own silences them all (Game Song). See the playlist's One At A
    /// Time.
    /// At Christmas a playlist has another in its place (Season Music). Its songs may come in and go out (the playlist's Fade
    /// In and Fade Out); a list of one song goes round without a gap.
    /// Tools > 429 Game > Audio > Set Up Music Playlists puts them on the radios and the EnemyManagers.
    /// </summary>
    [DisallowMultipleComponent]
    public class PlaylistPlayer : MonoBehaviour
    {
        [SerializeField] private MusicPlaylist playlist;
        [Tooltip("0: the same everywhere, like background music; 1: heard from here (3D).")]
        [Range(0f, 1f)]
        [SerializeField] private float spatialBlend;
        [Tooltip("A punch or a tap with a fist (or a flying punch), or a tap with a thing held in the hand (user, 2026-11-12: " +
                 "without gloves there's no fist), skips to the next song: the radios.")]
        [SerializeField] private bool punchToSkip;
        [Tooltip("At most one skip this often, in seconds.")]
        [Min(0f)]
        [SerializeField] private float skipCooldown = 1f;
        [Tooltip("Once this bool in the FSM named Done Fsm (on this object) is true, no new song starts (e.g. " +
                 "WhiteSpiderDown: the fight is won). Empty: songs go on for as long as this is on.")]
        [SerializeField] private string doneBool;
        [SerializeField] private string doneFsm = "EnemyManager";

        private AudioSource speaker;
        // What plays: Playlist, or the season's in its place.
        private MusicPlaylist list;
        // How far the song has come in, 0 to 1.
        private float gain = 1f;
        private bool held;
        private HutongGames.PlayMaker.FsmBool done;
        private int current = -1;
        private float nextSkip;
        private bool playing;
        // Silent, its song standing still, while another one is heard.
        private bool waiting;

        // Every player that's on, the newest last; and the games whose own song plays now.
        private static readonly List<PlaylistPlayer> players = new();
        private static readonly List<Object> games = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            players.Clear();
            games.Clear();
        }

        public MusicPlaylist Playlist
        {
            get => playlist;
            set => playlist = value;
        }

        /// <summary>Silent until let go (it goes out and comes in as the playlist says), its song standing still.</summary>
        public bool Held
        {
            get => held;
            set
            {
                if (held == value) return;
                held = value;
                if (!held) Newest();
                Sort();
            }
        }

        /// <summary>Starts the playlist from its first song (a random one when shuffled).</summary>
        public void Play()
        {
            current = -1;
            playing = true;
            held = false;
            list = SeasonMusic.For(playlist);
            Newest();
            // (Before its first note: the others are silent by then.)
            Sort();
            Next();
        }

        /// <summary>Ends the song playing and starts the next one, with the playlist's Skip Sound.</summary>
        public void Skip()
        {
            if (!playing) return;
            if (list != null && list.skipSound != null)
                AudioSource.PlayClipAtPoint(list.skipSound, transform.position, list.skipVolume);
            Next();
        }

        public void Stop()
        {
            playing = false;
            if (speaker != null) speaker.Stop();
            Sort();
        }

        /// <summary>A game's own song starts (a bonus round, a boxing fight): the playlists are silent until Game Song Over.</summary>
        public static void GameSong(Object game)
        {
            if (!games.Contains(game)) games.Add(game);
            Sort();
        }

        /// <summary>The game's own song is over: the playlists go on where they were.</summary>
        public static void GameSongOver(Object game)
        {
            if (games.Remove(game)) Sort();
        }

        private void OnEnable()
        {
            players.Add(this);
            if (playlist != null) Play();
        }

        private void OnDisable()
        {
            players.Remove(this);
            if (speaker != null && speaker.transform.parent != transform)
            {
                // (A fight's: its song goes out by itself, the manager is off by now.)
                if (speaker.isPlaying && list != null && list.fadeOut > 0f && gameObject.scene.isLoaded) speaker.gameObject.AddComponent<Leaving>().seconds = list.fadeOut;
                else Destroy(speaker.gameObject);
                speaker = null;
            }
            Stop();
        }

        private bool TakesTurns => playing && !held && list != null && list.oneAtATime;

        private void Newest()
        {
            if (players.Remove(this)) players.Add(this);
        }

        // Who is heard now: no playlist while a game's own song plays, else the newest fight's, else the newest radio's.
        private static void Sort()
        {
            games.RemoveAll(g => g == null);
            var heard = players.FindLast(p => p != null && p.TakesTurns && !p.punchToSkip) ?? players.FindLast(p => p != null && p.TakesTurns);
            foreach (var p in players)
            {
                if (p == null) continue;
                bool wait = p.playing && p.held || p.TakesTurns && (games.Count > 0 || p != heard);
                if (p.waiting == wait) continue;
                p.waiting = wait;
                if (p.speaker == null) continue;
                if (!wait) p.speaker.UnPause();
                else if (p.punchToSkip || p.list.fadeOut <= 0f)
                {
                    p.speaker.Pause();
                    if (p.list.fadeIn > 0f) p.gain = 0f;
                }
            }
        }

        // The song comes in, or goes out: before its end (it starts again by itself when it's the only one), or to wait.
        private void Fade()
        {
            if (list == null || (list.fadeIn <= 0f && list.fadeOut <= 0f)) return;
            // (In a pause nothing comes in. What has to go is gone by the time the sound is back.)
            if (AudioListener.pause && !waiting) return;
            bool ends = !speaker.loop && speaker.clip != null && speaker.time > speaker.clip.length - list.fadeOut;
            bool goes = waiting || ends;
            float seconds = goes ? list.fadeOut : list.fadeIn, to = goes ? 0f : 1f;
            gain = seconds > 0f ? Mathf.MoveTowards(gain, to, Time.unscaledDeltaTime / seconds) : to;
            speaker.volume = list.volume * gain;
            if (waiting && gain <= 0f && speaker.isPlaying) speaker.Pause();
        }

        private void Update()
        {
            if (!playing || speaker == null) return;
            Fade();
            // (Its fight is won: this time round is the last.)
            if (speaker.loop && !string.IsNullOrEmpty(doneBool) && Done()) speaker.loop = false;
            if (waiting || speaker.isPlaying) return;
            // Paused mid-song (time kept) isn't the end of it.
            if (speaker.clip != null && speaker.time > 0f && speaker.time < speaker.clip.length - 0.05f) return;
            if (Done()) { Stop(); return; }
            Next();
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!punchToSkip || Time.time < nextSkip) return;
            var hitter = collision.rigidbody;
            bool punch = Game.Combat.Fist.IsFistBall(hitter) || Game.Combat.Fist.IsFlyingFist(hitter);
            // No gloves, no fist (user, 2026-11-12): a tap with a thing in the hand skips too (not one thrown at it).
            bool tap = hitter != null && hitter.TryGetComponent(out UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable grab) && grab.isSelected;
            if (!punch && !tap) return;
            nextSkip = Time.time + skipCooldown;
            Skip();
        }

        private void Next()
        {
            var songs = list != null ? list.songs : null;
            if (songs == null || songs.Length == 0) { Stop(); return; }
            if (speaker == null) speaker = MakeSpeaker();
            int count = songs.Length;
            if (list.shuffle && count > 1)
            {
                int pick = Random.Range(0, count - 1);
                current = current >= 0 && pick >= current ? pick + 1 : pick;
            }
            else current = (current + 1) % count;
            // A missing song (taken out of the project) is skipped.
            for (int tries = 0; tries < count && songs[current] == null; tries++) current = (current + 1) % count;
            if (songs[current] == null) { Stop(); return; }
            speaker.clip = songs[current];
            gain = list.fadeIn > 0f ? 0f : 1f;
            speaker.volume = list.volume * gain;
            speaker.loop = count == 1;
            speaker.spatialBlend = spatialBlend;
            speaker.Play();
            if (waiting) speaker.Pause();
        }

        private AudioSource MakeSpeaker()
        {
            var child = new GameObject("Playlist Speaker");
            // (A fight's stands by itself, to go out after the manager is off.)
            if (string.IsNullOrEmpty(doneBool) || list.fadeOut <= 0f) child.transform.SetParent(transform, false);
            var source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.priority = 32;
            source.dopplerLevel = 0f;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.minDistance = 3f;
            source.maxDistance = 40f;
            return source;
        }

        // The fight is won: Done Bool in Done Fsm is true.
        private bool Done()
        {
            if (string.IsNullOrEmpty(doneBool)) return false;
            if (done == null)
            {
                foreach (var fsm in GetComponents<PlayMakerFSM>())
                {
                    if (fsm.FsmName == doneFsm) done = fsm.FsmVariables.FindFsmBool(doneBool);
                }
            }
            return done != null && done.Value;
        }

        /// <summary>On a fight's speaker once the fight is gone: the song goes out, then the speaker goes.</summary>
        private class Leaving : MonoBehaviour
        {
            public float seconds = 1f;
            private AudioSource source;
            private float from;

            private void Update()
            {
                if (source == null)
                {
                    if (!TryGetComponent(out source)) { Destroy(gameObject); return; }
                    from = source.volume;
                }
                source.volume -= Mathf.Max(from, 0.01f) * Time.unscaledDeltaTime / seconds;
                if (source.volume <= 0f || !source.isPlaying) Destroy(gameObject);
            }
        }
    }
}
