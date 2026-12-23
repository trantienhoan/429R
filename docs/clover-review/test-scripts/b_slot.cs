if (Game.Saving.SaveManager.Profile != "_claude_test") return "WRONG PROFILE " + Game.Saving.SaveManager.Profile;
var menu = UnityEngine.Object.FindAnyObjectByType<Game.Menus.SaveSlotMenu>(UnityEngine.FindObjectsInactive.Include);
menu.StartSlot(2); return "started slot 3 in " + Game.Saving.SaveManager.SaveFolder;
