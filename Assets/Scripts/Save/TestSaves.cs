using System;
using System.IO;
using UnityEngine;

namespace Game.Saving
{
    /// <summary>
    /// A build started with "-testsaves" plays in a throwaway save folder (Saves/_claude_test), so that trying out a build never
    /// opens a player's saves (with Steam on neither). Without the word: nothing.
    /// "-playtest" does the same for a person: a folder that stays (Saves/_playtest), and the first time playtest_slot1.json
    /// beside the game becomes its slot 1 (owner's checklist, 2026-12-25: the Fairy is free, three Boss Seeds for the trees).
    /// </summary>
    public static class TestSaves
    {
        public const string Word = "-testsaves", Folder = "_claude_test";
        public const string PlayWord = "-playtest", PlayFolder = "_playtest", Slot = "playtest_slot1.json";

        /// <summary>This is such a start: nobody's own folder is used, Steam's neither.</summary>
        public static bool On { get; private set; }

#if !UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        private static void Begin()
        {
            var words = Environment.GetCommandLineArgs();
            bool person = Array.IndexOf(words, PlayWord) >= 0;
            if (!person && Array.IndexOf(words, Word) < 0) return;
            On = true;
            SaveManager.Profile = person ? PlayFolder : Folder;
            if (person) FirstSlot();
            Debug.Log("[Save] Test start: saves go to '" + SaveManager.SaveFolder + "'.");
        }

        // Only into a folder that isn't there yet: what was played since is never written over.
        private static void FirstSlot()
        {
            try
            {
                string from = Path.Combine(Application.dataPath, "..", Slot);
                if (Directory.Exists(SaveManager.SaveFolder) || !File.Exists(from)) return;
                Directory.CreateDirectory(SaveManager.SaveFolder);
                File.Copy(from, SaveManager.SlotPath(1));
            }
            catch (Exception e) { Debug.LogWarning("[Save] The playtest slot couldn't be made (" + e.Message + ")."); }
        }
#endif
    }
}
