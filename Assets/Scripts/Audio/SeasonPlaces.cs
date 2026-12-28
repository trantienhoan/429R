using Game.Adventure;
using Game.Bonus;
using Game.Dreamland;
using Game.Enemies;
using Game.Menus;
using Game.Runner;
using Game.Saving;
using Game.Story;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Audio
{
    /// <summary>
    /// Plays the season's songs in the places that have none every day (Season Music's Places): it looks where the player is,
    /// ten times a second, and lets that place's Playlist Player play. It makes itself as the game scene loads, only when the
    /// theme has songs, and changes nothing but its own music. The songs take turns with the radios, the fights and the
    /// games' own songs as every playlist does (Playlist Player), and stop in a pause as they do.
    /// Silent on purpose: the opening, the first walk in the dark to the Fairy, the green paths, the hat tables, Dreamland, a
    /// boss before the last fight, and the ending (it has its own song).
    /// </summary>
    [DisallowMultipleComponent]
    public class SeasonPlaces : MonoBehaviour
    {
        private const string BossState = "BOSS", DropState = "Send death";

        private class Place
        {
            public string name;
            public MusicPlaylist list;
            // Coming back, the song goes on where it was (else it starts from the top).
            public bool goesOn;
            public PlaylistPlayer player;
        }

        private Place rooftop, lastBoss, backRoad, winterGames, now;
        private BackRoadRunner road;
        private SaveSlotMenu menu;
        private float nextLook, nextFind;

        /// <summary>For tests: the place whose song plays now ("" = none).</summary>
        public string Here => now != null ? now.name : "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Begin()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Make();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Make();

        private static void Make()
        {
            if (SeasonMusic.Now == null || FindAnyObjectByType<SeasonPlaces>() != null || FindAnyObjectByType<SaveSlotMenu>(FindObjectsInactive.Include) == null) return;
            new GameObject("Season Places").AddComponent<SeasonPlaces>();
        }

        private void Awake()
        {
            var songs = SeasonMusic.Now;
            rooftop = At("start rooftop", songs.rooftop, true);
            lastBoss = At("last boss", songs.lastBoss, false);
            backRoad = At("back road", songs.backRoad, false);
            winterGames = At("winter games", songs.winterGames, false);
        }

        private static Place At(string name, MusicPlaylist list, bool goesOn) =>
            SeasonMusic.Sings(list) ? new Place { name = name, list = list, goesOn = goesOn } : null;

        private void Update()
        {
            if (Time.unscaledTime < nextLook) return;
            nextLook = Time.unscaledTime + 0.1f;
            Go(Where());
        }

        private Place Where()
        {
            if (OpeningCutscene.IsPlaying || HealthWarning.IsShowing || DreamSession.IsAway) return null;
            // The start menu, till a slot is picked.
            if (!SaveManager.IsLoaded)
            {
                if (menu == null) menu = FindAnyObjectByType<SaveSlotMenu>();
                return menu != null && menu.isActiveAndEnabled ? rooftop : null;
            }
            if (!Checkpoints.HasResumed) return null;
            string state = GameStages.ActiveState();
            // (Only the last fight itself: a boss met anywhere else is in another state, and he's silent once he falls.)
            if (state == BossState) return PumpkinBossBrain.AnyFighting ? lastBoss : null;
            if (Road() is { } r && r.Now == BackRoadRunner.Phase.Chasing) return backRoad;
            if (FreePlay.On)
            {
                var play = FreePlay.Instance;
                return play.Now is FreePlay.Phase.Playing or FreePlay.Phase.Results && play.Game_ is SlimeFieldGame or SnowBowlingGame ? winterGames : null;
            }
            if (Practice.On || PumpkinBossBrain.AnyFighting) return null;
            switch (state)
            {
                // (The pumpkin drops: as it was. The first time that's silence, for the Fairy.)
                case DropState: return now;
                case "Stage 1 - The Start": break;
                case "Walk Tuttorial":
                case "Move to Fairy":
                    if (StoryStart.Current == StoryStart.Mode.FirstMeeting) return null;
                    break;
                default: return null;
            }
            // (The road's results are up, or he has just caught them.)
            if (Road() is { } caught && caught.Now == BackRoadRunner.Phase.Caught) return null;
            return StoryDarkWalk.Darkness < 0.5f ? rooftop : null;
        }

        // The start rooftop's back road (a new rooftop, a new one).
        private BackRoadRunner Road()
        {
            if (road != null) return road;
            road = null;   // (gone with its rooftop)
            if (Time.unscaledTime < nextFind) return null;
            nextFind = Time.unscaledTime + 1f;
            road = FindAnyObjectByType<BackRoadRunner>();
            return road;
        }

        private void Go(Place next)
        {
            if (next == now) return;
            if (now != null) now.player.Held = true;
            now = next;
            Debug.Log("[Season Music] " + (next != null ? next.name + ": " + next.list.name : "nothing here") + ".");
            if (next == null) return;
            if (next.player == null)
            {
                var place = new GameObject(next.name);
                place.SetActive(false);
                place.transform.SetParent(transform, false);
                next.player = place.AddComponent<PlaylistPlayer>();
                next.player.Playlist = next.list;
                place.SetActive(true);   // (it plays from here on)
            }
            else if (next.goesOn) next.player.Held = false;
            else next.player.Play();
        }
    }
}
