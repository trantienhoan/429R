using System.Collections.Generic;
using System.Linq;
using Game.Audio;
using HutongGames.PlayMaker.Actions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Audio > One Song At A Time (user, 2026-12-26: "Ensure only one background song plays at a
    /// time"; docs/429-music-cleanup-progress.md).
    /// - Set Up: every playlist in Assets/Data/Music gets One At A Time ticked, and the Living Room and the Playroom
    ///   fight (-EnemyManager 2 and 3 in the open scene) play their own song with a Playlist Player, as the Bedroom
    ///   fights do, instead of BG Music's Audio Play (once through, then silence; and dropped for a moment when a fight
    ///   got loud). Same songs, same loudness. BG Music's Damage to the radio stays. Safe to run again.
    /// - Back To Before: One At A Time off, and both fights on BG Music's Audio Play again.
    /// Save the scene after either.
    /// </summary>
    public static class OneSongMenu
    {
        private const string Folder = "Assets/Data/Music/", Root = "Tools/429 Game/Audio/One Song At A Time/";
        // As loud as before: an Audio Play that waits for its clip's end plays it at its volume (0.8) squared.
        private const float Loudness = 0.64f;
        private static readonly (string manager, string bossDown, string list)[] Fights =
        {
            ("-EnemyManager 2", "BigRoachDown", "Living Room Fight"), ("-EnemyManager 3", "BigRoach1Down", "Playroom Fight"),
        };

        [MenuItem(Root + "Set Up")]
        public static void SetUp()
        {
            var notes = new List<string>();
            foreach (var (name, bossDown, listName) in Fights)
            {
                var manager = Manager(name);
                if (manager == null) { notes.Add(name + ": not in the open scene"); continue; }
                string path = Folder + listName + ".asset";
                var list = AssetDatabase.LoadAssetAtPath<MusicPlaylist>(path);
                if (list == null)
                {
                    var song = Actions(manager).Select(x => x.action.oneShotClip.Value as AudioClip).FirstOrDefault(c => c != null);
                    if (song == null) { notes.Add(name + ": no song in its BG Music, left as it is"); continue; }
                    list = ScriptableObject.CreateInstance<MusicPlaylist>();
                    list.songs = new[] { song };
                    list.volume = Loudness;
                    AssetDatabase.CreateAsset(list, path);
                    notes.Add($"made {listName} ({song.name})");
                }
                notes.Add(MusicPlaylistSetupMenu.Battle(name, bossDown, list));
            }
            TakeTurns(true);
            Debug.Log("[One Song] " + string.Join("; ", notes) + "; one song at a time. Save the scene.");
        }

        [MenuItem(Root + "Back To Before")]
        public static void BackToBefore()
        {
            foreach (var (name, _, _) in Fights)
            {
                var manager = Manager(name);
                if (manager == null) continue;
                if (manager.TryGetComponent(out PlaylistPlayer player)) Undo.DestroyObjectImmediate(player);
                foreach (var (fsm, state, action) in Actions(manager))
                {
                    if (action.Enabled) continue;
                    Undo.RecordObject(fsm, "One Song back");
                    action.Enabled = true;
                    state.SaveActions();
                    EditorUtility.SetDirty(fsm);
                }
                EditorSceneManager.MarkSceneDirty(manager.scene);
            }
            TakeTurns(false);
            Debug.Log("[One Song] Back to before: the Living Room and Playroom fights on BG Music's Audio Play, songs may overlap. Save the scene.");
        }

        private static void TakeTurns(bool on)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:MusicPlaylist", new[] { Folder.TrimEnd('/') }))
            {
                var list = AssetDatabase.LoadAssetAtPath<MusicPlaylist>(AssetDatabase.GUIDToAssetPath(guid));
                if (list == null || list.oneAtATime == on) continue;
                list.oneAtATime = on;
                EditorUtility.SetDirty(list);
                AssetDatabase.SaveAssetIfDirty(list);
            }
        }

        private static GameObject Manager(string name) =>
            Object.FindObjectsByType<PlayMakerFSM>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(f => f.name == name && f.FsmName == "BG Music" && f.gameObject.scene.IsValid())?.gameObject;

        // The Audio Plays of the manager's BG Music, on or off.
        private static List<(PlayMakerFSM fsm, HutongGames.PlayMaker.FsmState state, AudioPlay action)> Actions(GameObject manager)
        {
            var found = new List<(PlayMakerFSM, HutongGames.PlayMaker.FsmState, AudioPlay)>();
            foreach (var fsm in manager.GetComponents<PlayMakerFSM>())
            {
                if (fsm.FsmName != "BG Music") continue;
                if (!fsm.Fsm.Initialized) fsm.Fsm.Init(fsm);
                foreach (var state in fsm.FsmStates)
                {
                    state.LoadActions();
                    foreach (var action in state.Actions.OfType<AudioPlay>()) found.Add((fsm, state, action));
                }
            }
            return found;
        }
    }
}
