using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Audio;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Audio > Christmas Songs (user, 2026-12-26: "now put in the Christmas soundtrack";
    /// docs/429-christmas-music-progress.md).
    /// - Set Up: the eight songs of plan/music/Christmas-Vol1 (copied as they are, streamed like the other songs), a playlist
    ///   for each radio, fight and place in Assets/Data/Music/Christmas, and Resources/Christmas Music, which says what plays
    ///   where. What is there already is kept, also with other songs in it: only what's missing is made. No scene, prefab or
    ///   everyday playlist is changed.
    /// - On: ticked, the Christmas theme has these songs. Off: the everyday ones again.
    /// - Check: what is missing, in the Console.
    /// </summary>
    public static class ChristmasMusicMenu
    {
        private const string Root = "Tools/429 Game/Audio/Christmas Songs/";
        private const string From = "plan/music/Christmas-Vol1/WAV/", Songs = "Assets/Audio/Music/Christmas/", Lists = "Assets/Data/Music/Christmas/",
            Everyday = "Assets/Data/Music/", Main = "Assets/Resources/" + SeasonMusic.ResourcePath + ".asset";
        private static readonly string[] Names =
        {
            "01-The-Knight-Before-Christmas", "02-Something-in-the-Presents", "03-Midnight-Toyshop", "04-Snowballs-Everywhere",
            "05-Trouble-Under-the-Tree", "06-King-of-the-Snowmen", "07-Run-Little-Knight", "08-Christmas-Playground",
        };

        // Each playlist: the everyday one it stands in for (null: a place of its own), its songs, loudness, seconds in and out.
        // The songs are some 8 dB softer than the everyday ones, so the fights are at full loudness.
        private static readonly (string name, string everyday, int[] songs, float volume, float fadeIn, float fadeOut)[] Plan =
        {
            ("Bedroom Radio (Christmas)", "Bedroom Radio", new[] { 2, 3, 1 }, 0.9f, 0.6f, 0.8f),
            ("Livingroom Radio (Christmas)", "Livingroom Radio", new[] { 3, 2, 8 }, 0.85f, 0.6f, 0.8f),
            ("JACK Radio (Christmas)", "JACK Radio", new[] { 8, 3, 2 }, 0.85f, 0.6f, 0.8f),
            ("PlayGround Radio (Christmas)", "PlayGround Radio", new[] { 8, 1, 3 }, 0.85f, 0.6f, 0.8f),
            ("Battle (Christmas)", "Battle", new[] { 4, 5 }, 1f, 0.3f, 0.8f),
            ("Living Room Fight (Christmas)", "Living Room Fight", new[] { 5 }, 1f, 0.3f, 0.8f),
            ("Playroom Fight (Christmas)", "Playroom Fight", new[] { 5 }, 1f, 0.3f, 0.8f),
            ("Bee Swarm (Christmas)", null, new[] { 5, 4 }, 1f, 0f, 0f),
            ("Start Rooftop (Christmas)", null, new[] { 1 }, 0.6f, 1f, 0.5f),
            ("Last Boss (Christmas)", null, new[] { 6 }, 1f, 0.3f, 1f),
            ("Back Road (Christmas)", null, new[] { 7 }, 0.85f, 0.3f, 0.6f),
            ("Winter Games (Christmas)", null, new[] { 8 }, 0.75f, 0.8f, 0.8f),
        };

        [MenuItem(Root + "Set Up")]
        public static void SetUp()
        {
            var notes = new List<string>();
            foreach (string name in Names) Song(name, notes);
            Folder(Lists);
            var made = Plan.ToDictionary(p => p.name, p => List(p.name, p.songs, p.volume, p.fadeIn, p.fadeOut, p.everyday, notes));
            var main = AssetDatabase.LoadAssetAtPath<SeasonMusic>(Main);
            if (main == null)
            {
                main = ScriptableObject.CreateInstance<SeasonMusic>();
                AssetDatabase.CreateAsset(main, Main);
                notes.Add("made " + SeasonMusic.ResourcePath);
            }
            var swaps = main.instead.Where(s => s != null && s.everyday != null).ToList();
            foreach (var p in Plan)
            {
                var everyday = p.everyday == null ? null : AssetDatabase.LoadAssetAtPath<MusicPlaylist>(Everyday + p.everyday + ".asset");
                if (everyday == null) continue;
                var swap = swaps.FirstOrDefault(s => s.everyday == everyday);
                if (swap == null) swaps.Add(swap = new SeasonMusic.Swap { everyday = everyday });
                if (swap.season == null) swap.season = made[p.name];
            }
            main.instead = swaps.ToArray();
            if (main.beeSwarm == null) main.beeSwarm = made["Bee Swarm (Christmas)"];
            if (main.rooftop == null) main.rooftop = made["Start Rooftop (Christmas)"];
            if (main.lastBoss == null) main.lastBoss = made["Last Boss (Christmas)"];
            if (main.backRoad == null) main.backRoad = made["Back Road (Christmas)"];
            if (main.winterGames == null) main.winterGames = made["Winter Games (Christmas)"];
            EditorUtility.SetDirty(main);
            AssetDatabase.SaveAssetIfDirty(main);
            Debug.Log("[Christmas Songs] " + (notes.Count > 0 ? string.Join("; ", notes) : "everything was there already") + ".");
            Check();
        }

        [MenuItem(Root + "On")]
        public static void Turn()
        {
            var main = AssetDatabase.LoadAssetAtPath<SeasonMusic>(Main);
            main.on = !main.on;
            EditorUtility.SetDirty(main);
            AssetDatabase.SaveAssetIfDirty(main);
            Debug.Log("[Christmas Songs] " + (main.on ? "On at Christmas." : "Off: the everyday songs."));
        }

        [MenuItem(Root + "On", true)]
        private static bool CanTurn()
        {
            var main = AssetDatabase.LoadAssetAtPath<SeasonMusic>(Main);
            Menu.SetChecked(Root + "On", main != null && main.on);
            return main != null && !Application.isPlaying;
        }

        [MenuItem(Root + "Check")]
        public static void Check()
        {
            var wrong = new List<string>();
            foreach (string name in Names)
            {
                var importer = AssetImporter.GetAtPath(Songs + name + ".wav") as AudioImporter;
                if (importer == null) wrong.Add("no song " + name);
                else if (importer.defaultSampleSettings.loadType != AudioClipLoadType.Streaming || importer.forceToMono) wrong.Add(name + " isn't streamed in stereo");
            }
            var main = AssetDatabase.LoadAssetAtPath<SeasonMusic>(Main);
            if (main == null) wrong.Add("no " + Main);
            else
            {
                foreach (var guid in AssetDatabase.FindAssets("t:MusicPlaylist", new[] { Everyday.TrimEnd('/') }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (path.StartsWith(Lists)) continue;
                    var list = AssetDatabase.LoadAssetAtPath<MusicPlaylist>(path);
                    var swap = main.instead.FirstOrDefault(s => s != null && s.everyday == list);
                    Full(list.name, swap?.season);
                }
                Full("the bee swarm", main.beeSwarm);
                Full("the start rooftop", main.rooftop);
                Full("the last boss", main.lastBoss);
                Full("the back road", main.backRoad);
                Full("the winter games", main.winterGames);
            }
            string says = "[Christmas Songs] " + (wrong.Count == 0 ? "All eight songs and every place are there" : "Missing (the everyday song plays, or none): " + string.Join("; ", wrong)) +
                          (main != null && !main.on ? ". They're switched off." : ".");
            if (wrong.Count == 0) Debug.Log(says);
            else Debug.LogWarning(says);

            void Full(string what, MusicPlaylist list)
            {
                if (list == null) wrong.Add(what + " has no Christmas playlist");
                else if (list.songs.Length == 0 || list.songs.Any(s => s == null)) wrong.Add(list.name + " has an empty song");
            }
        }

        // The file as it is, streamed (not unpacked into memory) as the game's other songs are.
        private static void Song(string name, List<string> notes)
        {
            string path = Songs + name + ".wav";
            if (!File.Exists(path))
            {
                if (!File.Exists(From + name + ".wav")) { notes.Add("no file " + From + name + ".wav"); return; }
                Folder(Songs);
                File.Copy(From + name + ".wav", path);
                notes.Add("song " + name);
            }
            if (AssetImporter.GetAtPath(path) == null) AssetDatabase.ImportAsset(path);
            if (!(AssetImporter.GetAtPath(path) is AudioImporter importer)) return;
            var settings = importer.defaultSampleSettings;
            if (settings.loadType == AudioClipLoadType.Streaming && !importer.forceToMono) return;
            settings.loadType = AudioClipLoadType.Streaming;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.7f;
            settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            settings.preloadAudioData = false;
            importer.defaultSampleSettings = settings;
            importer.forceToMono = false;
            importer.SaveAndReimport();
        }

        private static MusicPlaylist List(string name, int[] songs, float volume, float fadeIn, float fadeOut, string everyday, List<string> notes)
        {
            string path = Lists + name + ".asset";
            var list = AssetDatabase.LoadAssetAtPath<MusicPlaylist>(path);
            if (list != null) return list;
            list = ScriptableObject.CreateInstance<MusicPlaylist>();
            list.songs = songs.Select(n => AssetDatabase.LoadAssetAtPath<AudioClip>(Songs + Names[n - 1] + ".wav")).ToArray();
            list.shuffle = false;   // (the first song is the place's own)
            list.volume = volume;
            list.fadeIn = fadeIn;
            list.fadeOut = fadeOut;
            // (The scratch of a radio that's skipped, as every day.)
            var same = everyday == null ? null : AssetDatabase.LoadAssetAtPath<MusicPlaylist>(Everyday + everyday + ".asset");
            if (same != null)
            {
                list.skipSound = same.skipSound;
                list.skipVolume = same.skipVolume;
            }
            AssetDatabase.CreateAsset(list, path);
            notes.Add("playlist " + name);
            return list;
        }

        private static void Folder(string path)
        {
            path = path.TrimEnd('/');
            if (AssetDatabase.IsValidFolder(path)) return;
            string above = Path.GetDirectoryName(path).Replace('\\', '/');
            Folder(above);
            AssetDatabase.CreateFolder(above, Path.GetFileName(path));
        }
    }
}
