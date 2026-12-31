using System.Collections;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Game.Castle.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Connected Castle > Try It Now: presses Play on a practice save of its own (Saves/_castle_try) with
    /// Steam off, goes past the opening and the save menu and starts the run in Storage. The three real slots, the
    /// achievements and the switch stay as they are, whether the castle is on or off. The practice save is thrown away.
    /// </summary>
    [InitializeOnLoad]
    public static class CastleTry
    {
        private const string Profile = "_castle_try", Key = "429.CastleTry";
        private const string Item = "Tools/429 Game/Connected Castle/Try It Now (A Practice Save, Starts In Storage)";
        private const System.Reflection.BindingFlags Any = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance;
        private static float slotAt;

        static CastleTry()
        {
            EditorApplication.playModeStateChanged += OnPlayMode;
            // (Scripts compiled right after a try: its save is still there.)
            EditorApplication.delayCall += () => { if (!EditorApplication.isPlayingOrWillChangePlaymode && !SessionState.GetBool(Key, false)) ThrowAway(); };
        }

        [MenuItem(Item, priority = 0)]
        public static void Go()
        {
            SessionState.SetBool(Key, true);
            EditorApplication.isPlaying = true;
        }

        [MenuItem(Item, true)]
        private static bool CanGo() => !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling;

        // Before the game lays its flow out.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Early()
        {
            if (SessionState.GetBool(Key, false)) CastleSettings.ThisPlay = true;
        }

        private static string Folder => Path.Combine(Application.persistentDataPath, "Saves", Profile);

        private static void ThrowAway()
        {
            if (Directory.Exists(Folder)) Directory.Delete(Folder, true);
        }

        private static void OnPlayMode(PlayModeStateChange change)
        {
            if (!SessionState.GetBool(Key, false)) return;
            if (change == PlayModeStateChange.EnteredPlayMode)
            {
                typeof(Game.Steam.SteamBootstrap).GetProperty("Initialized")?.SetValue(null, false);
                Game.Saving.SaveManager.Profile = Profile;
                ThrowAway();
                slotAt = -1f;
                EditorApplication.update += Step;
            }
            else if (change == PlayModeStateChange.EnteredEditMode)
            {
                EditorApplication.update -= Step;
                SessionState.SetBool(Key, false);
                // (The game writes its slot a moment after Play stops.)
                double at = EditorApplication.timeSinceStartup + 5;
                EditorApplication.CallbackFunction clean = null;
                clean = () =>
                {
                    if (EditorApplication.timeSinceStartup < at) return;
                    EditorApplication.update -= clean;
                    if (!EditorApplication.isPlaying) ThrowAway();
                };
                EditorApplication.update += clean;
            }
        }

        private static void Step()
        {
            if (!EditorApplication.isPlaying) return;
            if (Game.Saving.SaveManager.Profile != Profile)
            {
                EditorApplication.update -= Step;
                Debug.LogError("[Castle] The practice save isn't the one in use: stopped before anything is written.");
                EditorApplication.isPlaying = false;
                return;
            }
            if (slotAt >= 0f)
            {
                if (!Game.Saving.Checkpoints.HasResumed || Time.realtimeSinceStartup - slotAt < 1.5f || Game.GameStages.Fsm() == null) return;
                EditorApplication.update -= Step;
                Game.GameStages.Fsm().Fsm.SetState("Clean Stage 1");
                Debug.Log("[Castle] Try it: a practice run, on its way to Storage. Your own slots aren't used. Press Play again to stop.");
                return;
            }
            var opening = Object.FindAnyObjectByType<Game.Menus.OpeningCutscene>();
            var skipping = typeof(Game.Menus.OpeningCutscene).GetField("skipping", Any);
            if (opening != null && !(bool)skipping.GetValue(opening))
            {
                skipping.SetValue(opening, true);
                opening.StopAllCoroutines();
                opening.StartCoroutine((IEnumerator)typeof(Game.Menus.OpeningCutscene).GetMethod("SkipOut", Any).Invoke(opening, null));
            }
            foreach (var warning in Object.FindObjectsByType<Game.Menus.HealthWarning>(FindObjectsSortMode.None))
            {
                if (!warning.enabled) continue;
                typeof(Game.Menus.HealthWarning).GetField("shownAt", Any)?.SetValue(warning, -100f);
                typeof(Game.Menus.HealthWarning).GetField("closing", Any)?.SetValue(warning, true);
            }
            var menu = Object.FindAnyObjectByType<Game.Menus.SaveSlotMenu>(FindObjectsInactive.Include);
            if (menu == null || typeof(Game.Menus.SaveSlotMenu).GetField("step", Any).GetValue(menu).ToString() != "Open") return;
            menu.StartSlot(2);
            slotAt = Time.realtimeSinceStartup;
        }
    }
}
