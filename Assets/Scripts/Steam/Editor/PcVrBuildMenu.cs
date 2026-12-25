using System;
using System.IO;
using System.Linq;
using System.Text;
using Game.Steam;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Build > PC VR Build (Windows) (owner, 2026-12-25): the full game for a PC headset, into a folder of its
    /// own with today's date (Builds/429_PCVR_[date]). It never writes over another build, never makes the demo, changes no
    /// project setting and sends nothing anywhere. The result is in the Console and in Builds/last_pcvr_build.txt.
    /// With steam_appid.txt beside it the game starts from its folder, with playtest_log.txt it writes the playtest's coin log: leave
    /// both files out of an upload to Steam. "Playtest.bat" starts it on saves of its own (TestSaves), slot 1 from Tools/Playtest.
    /// </summary>
    public static class PcVrBuildMenu
    {
        private const string Folder = "Builds/429_PCVR_", Result = "Builds/last_pcvr_build.txt";

        [MenuItem("Tools/429 Game/Build/PC VR Build (Windows)", false, 0)]
        public static void Build()
        {
            string no = WhyNot();
            if (no != null)
            {
                Say("NOT BUILT: " + no);
                return;
            }
            Say("BUILDING since " + DateTime.Now.ToString("HH:mm:ss"));
            EditorApplication.delayCall += Make;   // (the menu answers first: a build holds the Editor for minutes)
        }

        /// <summary>Why it can't build now; null if it can.</summary>
        public static string WhyNot()
        {
            if (EditorApplication.isPlaying || EditorApplication.isCompiling || EditorApplication.isUpdating) return "Unity is playing or compiling.";
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64) return "the build target isn't Windows (File > Build Profiles).";
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) return $"'{SceneManager.GetSceneAt(i).name}' has unsaved changes, and a build takes the saved scene.";
            if (PlayerSettings.GetScriptingDefineSymbols(UnityEditor.Build.NamedBuildTarget.Standalone).Split(';').Contains(DemoBuild.Define)) return "the project is set to the demo.";
            return null;
        }

        private static void Make()
        {
            string day = Folder + DateTime.Now.ToString("yyyy-MM-dd"), folder = day;
            for (int i = 2; Directory.Exists(folder); i++) folder = day + "_" + i;
            Directory.CreateDirectory(folder);
            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = $"{folder}/{PlayerSettings.productName}.exe",
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            var sum = report.summary;
            var words = new StringBuilder();
            words.AppendLine($"{sum.result}: {options.locationPathName}");
            words.AppendLine($"{sum.totalSize / (1024f * 1024f):0} MB, {sum.totalTime.TotalMinutes:0.0} min, {sum.totalErrors} errors, {sum.totalWarnings} warnings, scenes {string.Join(", ", options.scenes)}");
            foreach (var m in report.steps.SelectMany(s => s.messages).Where(m => m.type is LogType.Error or LogType.Exception).Take(20)) words.AppendLine(m.content);
            if (sum.result == BuildResult.Succeeded && File.Exists("steam_appid.txt")) File.Copy("steam_appid.txt", folder + "/steam_appid.txt", false);
            if (sum.result == BuildResult.Succeeded) File.WriteAllText(folder + "/" + Game.Coins.CoinLog.Ask, "With this file here the game writes a line for every finished game to Playtest/Clover_Coins.csv beside its saves.\nLeave it out of an upload to Steam.\n");
            const string slot = "Tools/Playtest/" + Game.Saving.TestSaves.Slot;
            if (sum.result == BuildResult.Succeeded && File.Exists(slot))
            {
                File.Copy(slot, folder + "/" + Game.Saving.TestSaves.Slot, false);
                File.WriteAllText(folder + "/Playtest.bat", $"@start \"\" \"%~dp0{PlayerSettings.productName}.exe\" {Game.Saving.TestSaves.PlayWord}\r\n");
            }
            Say(words.ToString());
        }

        private static void Say(string words)
        {
            Directory.CreateDirectory("Builds");
            File.WriteAllText(Result, words);
            Debug.Log("[PC VR Build] " + words);
        }
    }
}
